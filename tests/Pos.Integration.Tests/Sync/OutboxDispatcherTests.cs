using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pos.Kernel.Results;
using Pos.Persistence;

namespace Pos.Integration.Tests.Sync;

public class OutboxDispatcherTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DispatchAsync_EarlierTransactionStillOpen_WaitsForIt()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        var commitFirst = await harness.AddAndHoldAsync("first");
        await harness.AddAsync("second");

        Assert.Equal(0, await harness.DispatchAsync());
        await commitFirst();

        Assert.Equal(2, await harness.DispatchAsync());
        Assert.Equal("1:first,2:second", await harness.NumberedAsync());
    }

    // The later event of an aggregate may come from a transaction that started writing earlier.
    // While an unrelated transaction between both is open, it must not be numbered first.
    [Fact]
    public async Task DispatchAsync_OlderTransactionWritingLater_KeepsTheOrderOfWriting()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();
        var hasId = new TaskCompletionSource();
        var go = new TaskCompletionSource();

        var older = scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                var module = scope.ServiceProvider.GetRequiredService<Persistence.ModuleADbContext>();
                module.Items.Add(new Persistence.ItemA { Id = Guid.CreateVersion7() });
                await module.SaveChangesAsync(ct);
                hasId.SetResult();
                await go.Task.WaitAsync(ct);
                await OutboxHarness.AddAsync(scope.ServiceProvider, "later", ct);
                return Result.Success();
            },
            Token);
        await await Task.WhenAny(hasId.Task, older);

        var commitUnrelated = await harness.AddAndHoldAsync("unrelated");
        await harness.AddAsync("earlier");
        go.SetResult();
        await older;

        Assert.Equal(0, await harness.DispatchAsync());
        await commitUnrelated();

        Assert.Equal(3, await harness.DispatchAsync());
        Assert.Equal("1:unrelated,2:earlier,3:later", await harness.NumberedAsync());
    }

    [Fact]
    public async Task DispatchAsync_RolledBackEvent_LeavesNoGap()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await harness.AddAsync("first");
        await harness.AddAsync("rejected", Result.Failure(new Error("test.rejected")));
        await harness.AddAsync("third");

        await harness.DispatchAsync();

        Assert.Equal("1:first,2:third", await harness.NumberedAsync());
    }

    [Fact]
    public async Task DispatchAsync_SmallBatches_ContinueTheSequence()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        foreach (var name in new[] { "a", "b", "c" })
        {
            await harness.AddAsync(name);
        }

        Assert.Equal(2, await harness.DispatchAsync(batchSize: 2));
        Assert.Equal(1, await harness.DispatchAsync(batchSize: 2));
        Assert.Equal(0, await harness.DispatchAsync(batchSize: 2));

        Assert.Equal("1:a,2:b,3:c", await harness.NumberedAsync());
    }

    [Fact]
    public async Task DispatchAsync_ConcurrentDispatchers_AssignEachNumberOnce()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        for (var i = 0; i < 40; i++)
        {
            await harness.AddAsync($"event-{i}");
        }

        var counts = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => harness.DispatchAsync(batchSize: 5)));

        Assert.Equal(40, counts.Sum());
        Assert.Equal(1L, await harness.Database.ScalarAsync<long>("SELECT min(node_seq) FROM sync.outbox"));
        Assert.Equal(40L, await harness.Database.ScalarAsync<long>("SELECT max(node_seq) FROM sync.outbox"));
        Assert.Equal(40L, await harness.Database.ScalarAsync<long>("SELECT count(DISTINCT node_seq) FROM sync.outbox"));
    }

    [Fact]
    public async Task DispatchAsync_WhileAnotherDispatcherRuns_Waits()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await harness.AddAsync("first");
        await using var other = new NpgsqlConnection(harness.Database.OwnerConnectionString);
        await other.OpenAsync(Token);
        await using var transaction = await other.BeginTransactionAsync(Token);
        await using (var take = new NpgsqlCommand(
            $"SELECT pg_advisory_xact_lock({Pos.Sync.OutboxDispatcher.LockKey})", other, transaction))
        {
            await take.ExecuteNonQueryAsync(Token);
        }

        var dispatching = harness.DispatchAsync();
        await EventuallyAsync(async () => await harness.Database.ScalarAsync<long>(
            "SELECT count(*) FROM pg_locks WHERE locktype = 'advisory' AND NOT granted " +
            "AND database = (SELECT oid FROM pg_database WHERE datname = current_database())") == 1);
        Assert.False(dispatching.IsCompleted);
        await transaction.CommitAsync(Token);

        Assert.Equal(1, await dispatching);
    }

    [Fact]
    public async Task Service_Running_NumbersEventsRecoversFromAFailureAndStops()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        var service = Assert.Single(harness.HostedServices);
        await harness.Database.AsOwnerAsync("REVOKE UPDATE ON sync.outbox FROM pos_app");
        await harness.AddAsync("first");

        await service.StartAsync(Token);
        await Task.Delay(TimeSpan.FromSeconds(1), Token);
        Assert.Equal("", await harness.NumberedAsync());
        await harness.Database.AsOwnerAsync("GRANT UPDATE ON sync.outbox TO pos_app");

        await EventuallyAsync(async () =>
        {
            harness.Clock.Advance(TimeSpan.FromSeconds(30));
            return await harness.NumberedAsync() == "1:first";
        });
        await service.StopAsync(Token);
    }

    // A dump restored into a new cluster keeps transaction ids that the cluster has not reached.
    [Fact]
    public async Task DispatchAsync_RowFromAnotherCluster_IsNumbered()
    {
        await using var harness = await OutboxHarness.CreateAsync(postgres);
        await harness.Database.AsOwnerAsync(
            """
            INSERT INTO sync.outbox
                (event_id, aggregate_type, aggregate_id, event_type, schema_version, occurred_at, payload, xact_id)
            VALUES (uuidv7(), 'sample_aggregate', uuidv7(), 'sample', 1, now(), '{"name": "restored"}', '9000000000')
            """);

        Assert.Equal(1, await harness.DispatchAsync());
    }

    private static async Task EventuallyAsync(Func<Task<bool>> condition)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        while (!await condition())
        {
            Assert.True(started.Elapsed < TimeSpan.FromSeconds(20), "The expected state never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(50), Token);
        }
    }
}
