using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pos.Audit;
using Pos.Audit.Contracts;
using Pos.Integration.Tests.Persistence;
using Pos.Kernel.Results;
using Pos.Persistence;
using Pos.Server.Persistence;

namespace Pos.Integration.Tests.Audit;

public class AuditWriterTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static readonly Guid User = new("0197a000-0000-7000-8000-000000000001");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static AuditRecord Record(string action = "user.update") => new(action, "user", User);

    [Fact]
    public async Task WriteAsync_WithoutTransaction_ThrowsAndWritesNothing()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IAuditWriter>().WriteAsync(Record(), Token));

        Assert.Empty(await harness.ReadAsync());
    }

    [Theory]
    [InlineData(true, 1L)]
    [InlineData(false, 0L)]
    public async Task WriteAsync_WithBusinessChange_CommitsBothOrNeither(bool succeeds, long expected)
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();

        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                var module = scope.ServiceProvider.GetRequiredService<ModuleADbContext>();
                module.Items.Add(new ItemA { Id = Guid.CreateVersion7() });
                await module.SaveChangesAsync(ct);
                await scope.ServiceProvider.GetRequiredService<IAuditWriter>().WriteAsync(Record(), ct);
                return succeeds ? Result.Success() : Result.Failure(new Error("test.rejected"));
            },
            Token);

        Assert.Equal(expected, (await harness.ReadAsync()).Count);
        Assert.Equal(expected, await harness.Database.ScalarAsync<long>("SELECT count(*) FROM test_a.item"));
    }

    [Fact]
    public async Task WriteAsync_Record_StoresEveryField()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        var record = Record() with
        {
            EntityId = Guid.CreateVersion7(),
            AuthorizedBy = Guid.CreateVersion7(),
            Before = new { FullName = "Ana", Limit = 10.50m },
            After = new { FullName = "Ñandú", Limit = 12m },
            Reason = "Cambio de nombre",
            DeviceId = Guid.CreateVersion7(),
        };

        await harness.WriteAsync(record);

        var entry = Assert.Single(await harness.ReadAsync());
        Assert.Equal(
            (record.Action, record.EntityType, record.EntityId, record.UserId, record.AuthorizedBy, record.Reason, record.DeviceId),
            (entry.Action, entry.EntityType, entry.EntityId, entry.UserId, entry.AuthorizedBy, entry.Reason, entry.Device));
        Assert.Equal(harness.Node.NodeId, entry.NodeId);
        Assert.Equal(AuditHarness.Now, entry.OccurredAt);
        Assert.Equal(new DateOnly(2026, 3, 3), entry.BusinessDate);
        Assert.Equal(1L, await harness.Database.ScalarAsync<long>(
            """
            SELECT count(*) FROM audit.entry
            WHERE before = '{"fullName": "Ana", "limit": 10.50}'::jsonb
              AND after = '{"fullName": "Ñandú", "limit": 12}'::jsonb
            """));
    }

    [Fact]
    public async Task WriteAsync_SeveralRecords_ChainsThemAsStored()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        await harness.WriteAsync(Record("first") with { After = new { Rate = 1.20m, Big = 1e30, Text = "a\"\\\n<ñ>" } });
        await harness.WriteAsync(Record("second") with { Before = new[] { 3, 1, 2 } });
        await harness.WriteAsync(new AuditRecord("sign_in.failed", "user", null));
        await harness.WriteAsync(Record("numbers") with
        {
            After = new { aa = new[] { 1e-7, double.MaxValue, -0.0, 100.5, 0.1 }, b = float.MaxValue },
        });

        AssertChain(await harness.ReadAsync(), count: 4);
    }

    [Fact]
    public async Task WriteAsync_ClockFinerThanMicroseconds_HashesWhatIsStored()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        harness.Clock.Advance(TimeSpan.FromTicks(7));

        await harness.WriteAsync(Record());

        AssertChain(await harness.ReadAsync(), count: 1);
    }

    [Fact]
    public async Task WriteAsync_AnotherTransactionHoldingTheChain_Waits()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await using var holder = new NpgsqlConnection(harness.Database.OwnerConnectionString);
        await holder.OpenAsync(Token);
        await using var transaction = await holder.BeginTransactionAsync(Token);
        await using var hold = new NpgsqlCommand(
            $"SELECT pg_advisory_xact_lock({0x41554454}, hashtext('{harness.Node.NodeId}'))", holder, transaction);
        await hold.ExecuteNonQueryAsync(Token);

        var writing = harness.WriteAsync(Record());
        var finished = await Task.WhenAny(writing, Task.Delay(TimeSpan.FromSeconds(2), Token));
        Assert.NotSame(writing, finished);

        await transaction.CommitAsync(Token);
        await writing;

        Assert.Single(await harness.ReadAsync());
    }

    [Fact]
    public async Task WriteAsync_TwiceInOneTransaction_ChainsBoth()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await using var scope = harness.CreateScope();

        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                var writer = scope.ServiceProvider.GetRequiredService<IAuditWriter>();
                await writer.WriteAsync(Record("first"), ct);
                await writer.WriteAsync(Record("second"), ct);
                return Result.Success();
            },
            Token);

        AssertChain(await harness.ReadAsync(), count: 2);
    }

    [Fact]
    public async Task WriteAsync_Concurrently_NeverForksTheChain()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => harness.WriteAsync(Record($"action_{i}"))));

        AssertChain(await harness.ReadAsync(), count: 20);
    }

    [Fact]
    public async Task WriteAsync_AnotherNode_StartsItsOwnChain()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record());

        harness.Node.NodeId = new Guid("0197a000-0000-7000-8000-00000000000b");
        await harness.WriteAsync(Record());

        var entries = await harness.ReadAsync();
        Assert.All(entries, e => Assert.Equal(1L, e.Seq));
        Assert.All(entries, e => Assert.Equal(new byte[32], e.PrevHash));
    }

    [Theory]
    [InlineData("UPDATE audit.entry SET reason = 'other'")]
    [InlineData("UPDATE audit.entry_default SET reason = 'other'")]
    [InlineData("DELETE FROM audit.entry")]
    [InlineData("DELETE FROM audit.entry_default")]
    [InlineData("TRUNCATE audit.entry")]
    [InlineData("DROP TABLE audit.entry")]
    [InlineData("DELETE FROM audit.anchor")]
    [InlineData("TRUNCATE audit.entry_default")]
    [InlineData("ALTER TABLE audit.entry DETACH PARTITION audit.entry_default")]
    [InlineData("CREATE TABLE audit.other (id int)")]
    public async Task Audit_AppRoleRewritingHistory_IsRejected(string sql)
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record());

        var exception = await Assert.ThrowsAsync<PostgresException>(() => harness.Database.AsAppAsync(sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    [Fact]
    public async Task Anchor_AppRoleInsertingAndUpdating_IsAllowed()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        await harness.Database.AsAppAsync(
            "INSERT INTO audit.anchor VALUES (uuidv7(), sha256('a'), '2026-03-01'); " +
            "UPDATE audit.anchor SET last_date = '2026-03-02'");

        Assert.Equal(1L, await harness.Database.ScalarAsync<long>(
            "SELECT count(*) FROM audit.anchor WHERE last_date = '2026-03-02'"));
    }

    [Fact]
    public async Task Migrate_RunAgain_KeepsThePrivilegesOfEachTable()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        await harness.Database.MigrateAsync([.. ModuleOrder.Modules]);

        Assert.True(await harness.Database.ScalarAsync<bool>(
            """
            SELECT has_table_privilege('pos_app', 'audit.anchor', 'UPDATE')
               AND NOT has_table_privilege('pos_app', 'audit.entry', 'UPDATE')
            """));
    }

    // Recomputing from what was read back proves that the stored form hashes like the written one.
    private static void AssertChain(List<AuditEntry> entries, int count)
    {
        Assert.Equal(Enumerable.Range(1, count).Select(i => (long)i), entries.Select(e => e.Seq));

        var previous = new byte[32];
        foreach (var entry in entries)
        {
            Assert.Equal(previous, entry.PrevHash);
            Assert.Equal(AuditHash.Compute(entry), entry.Hash);
            previous = entry.Hash;
        }
    }
}
