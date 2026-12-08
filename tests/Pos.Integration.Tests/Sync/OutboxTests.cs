using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pos.Integration.Tests.Persistence;
using Pos.Kernel.Results;
using Pos.Persistence;
using Pos.Sync.Contracts;

namespace Pos.Integration.Tests.Sync;

public class OutboxTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddAsync_WithoutTransaction_ThrowsAndWritesNothing()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => OutboxHarness.AddAsync(scope.ServiceProvider, "loose", Token));

        Assert.Equal(0L, await CountAsync(harness));
    }

    [Fact]
    public async Task AddAsync_AfterTransactionEnded_Throws()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                await OutboxHarness.AddAsync(scope.ServiceProvider, "inside", ct);
                return Result.Success();
            },
            Token);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => OutboxHarness.AddAsync(scope.ServiceProvider, "after", Token));

        Assert.Equal(1L, await CountAsync(harness));
    }

    [Theory]
    [InlineData(true, 1L)]
    [InlineData(false, 0L)]
    public async Task AddAsync_WithBusinessChange_CommitsBothOrNeither(bool succeeds, long expected)
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();

        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                var module = scope.ServiceProvider.GetRequiredService<ModuleADbContext>();
                module.Items.Add(new ItemA { Id = Guid.CreateVersion7() });
                await module.SaveChangesAsync(ct);
                await OutboxHarness.AddAsync(scope.ServiceProvider, "change", ct);
                return succeeds ? Result.Success() : Result.Failure(new Error("test.rejected"));
            },
            Token);

        Assert.Equal(expected, await CountAsync(harness));
        Assert.Equal(expected, await harness.Database.ScalarAsync<long>("SELECT count(*) FROM test_a.item"));
    }

    [Fact]
    public async Task AddAsync_Event_StoresTheEnvelope()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();
        var aggregate = new Guid("0197a000-0000-7000-8000-000000000001");
        var target = new Guid("0197a000-0000-7000-8000-000000000002");

        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                await scope.ServiceProvider.GetRequiredService<IOutbox>()
                    .AddAsync(new SampleEvent(aggregate, "Ñandú", 12.50m), target, ct);
                return Result.Success();
            },
            Token);

        var matches = await harness.Database.ScalarAsync<long>(
            $$"""
            SELECT count(*) FROM sync.outbox
            WHERE event_type = 'sample' AND aggregate_type = 'sample_aggregate' AND schema_version = 3
              AND aggregate_id = '{{aggregate}}' AND target_node_id = '{{target}}'
              AND occurred_at = '2026-03-04T05:06:07Z' AND node_seq IS NULL AND sent_at IS NULL
              AND substring(event_id::text, 15, 1) = '7'
              AND payload = '{"aggregateId": "{{aggregate}}", "name": "Ñandú", "amount": 12.50}'::jsonb
            """);

        Assert.Equal(1L, matches);
    }

    [Theory]
    [InlineData("UPDATE sync.outbox SET payload = '{}'")]
    [InlineData("UPDATE sync.outbox SET event_type = 'other'")]
    [InlineData("UPDATE sync.outbox SET target_node_id = gen_random_uuid()")]
    [InlineData("UPDATE sync.outbox SET xact_id = '1'")]
    [InlineData("UPDATE sync.outbox SET node_seq = 99")]
    [InlineData("UPDATE sync.outbox SET node_seq = NULL")]
    [InlineData("DELETE FROM sync.outbox")]
    public async Task Outbox_AppRoleChangingANumberedEvent_IsRejected(string sql)
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await harness.AddAsync("first");
        await harness.DispatchAsync();

        await Assert.ThrowsAsync<PostgresException>(() => harness.Database.AsAppAsync(sql));
    }

    [Theory]
    [InlineData("node_seq", "1000000")]
    [InlineData("sent_at", "now()")]
    [InlineData("xact_id", "'1'")]
    public async Task Outbox_AppRoleInsertingDispatchColumns_IsRejected(string column, string value)
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);

        await Assert.ThrowsAsync<PostgresException>(() => harness.Database.AsAppAsync(
            $$"""
            INSERT INTO sync.outbox
                (event_id, aggregate_type, aggregate_id, event_type, schema_version, occurred_at, payload, {{column}})
            VALUES (uuidv7(), 'sample_aggregate', uuidv7(), 'sample', 1, now(), '{}', {{value}})
            """));
    }

    [Fact]
    public async Task Outbox_AppRoleMarkingAsSent_IsAllowed()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await harness.AddAsync("first");
        await harness.DispatchAsync();

        await harness.Database.AsAppAsync("UPDATE sync.outbox SET sent_at = now()");

        Assert.Equal(1L, await harness.Database.ScalarAsync<long>("SELECT count(sent_at) FROM sync.outbox"));
    }

    private static Task<long> CountAsync(OutboxHarness harness) =>
        harness.Database.ScalarAsync<long>("SELECT count(*) FROM sync.outbox");
}
