using Microsoft.Extensions.Logging;
using Npgsql;
using Pos.Audit;
using Pos.Audit.Contracts;

namespace Pos.Integration.Tests.Audit;

public class AuditPartitionTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    // AuditHarness.Now falls in a month that migrate does not create: it lands in the default one.
    private const string MovedPartition = "audit.entry_2026_03";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static AuditRecord Record() => new("user.update", "user", null);

    [Fact]
    public async Task Migrate_NewDatabase_CreatesTheCurrentMonthAndTwoMore()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        Assert.Equal(3L, await harness.Database.ScalarAsync<long>(
            """
            SELECT count(to_regclass('audit.entry_' || to_char(current_date + make_interval(months => ahead), 'YYYY_MM')))
            FROM generate_series(0, 2) AS ahead
            """));
    }

    [Fact]
    public async Task EnsurePartitions_EntriesInTheDefaultPartition_MovesThemAndTheChainHolds()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record());
        await harness.WriteAsync(Record());
        Assert.Equal(2L, await CountAsync(harness, "audit.entry_default"));

        await harness.Database.AsAppAsync(AuditDbContext.EnsurePartitionsSql);
        await harness.Database.AsAppAsync(AuditDbContext.EnsurePartitionsSql);
        await harness.WriteAsync(Record());

        Assert.Equal(0L, await CountAsync(harness, "audit.entry_default"));
        Assert.Equal(3L, await CountAsync(harness, MovedPartition));
        var verification = await harness.VerifyAsync();
        Assert.Equal(3L, verification.Entries);
        Assert.Empty(verification.Breaks);
    }

    [Theory]
    [InlineData("UPDATE audit.entry_2026_03 SET reason = 'x'", PostgresErrorCodes.InsufficientPrivilege)]
    [InlineData("DELETE FROM audit.entry_2026_03", PostgresErrorCodes.InsufficientPrivilege)]
    [InlineData("INSERT INTO audit.entry_2026_03 SELECT * FROM audit.entry_2026_03", PostgresErrorCodes.CheckViolation)]
    public async Task NewPartition_AppRoleRewritingHistory_IsRejected(string sql, string sqlState)
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record());
        await harness.Database.AsAppAsync(AuditDbContext.EnsurePartitionsSql);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => harness.Database.AsAppAsync(sql));

        Assert.Equal(sqlState, exception.SqlState);
    }

    [Fact]
    public async Task EnsurePartitions_EntryDatedFarAhead_CreatesNoPartitionForIt()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        harness.Clock.Advance(TimeSpan.FromDays(365 * 50));
        await harness.WriteAsync(Record());

        await harness.Database.AsAppAsync(AuditDbContext.EnsurePartitionsSql);

        Assert.Equal(1L, await CountAsync(harness, "audit.entry_default"));
    }

    [Fact]
    public async Task EnsurePartitions_Function_IsGuarded()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        Assert.True(await harness.Database.ScalarAsync<bool>(
            """
            SELECT p.prosecdef
               AND p.proconfig @> ARRAY['search_path=audit, pg_temp']
               AND NOT EXISTS (SELECT FROM aclexplode(p.proacl) a WHERE a.grantee = 0)
            FROM pg_proc p WHERE p.oid = 'audit.ensure_partitions()'::regprocedure
            """));
    }

    [Fact]
    public async Task MaintenanceService_Started_CreatesPartitionsAndLogsABrokenChain()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record());
        await harness.Database.AsOwnerAsync("UPDATE audit.entry SET reason = 'x'");
        var service = Assert.Single(harness.HostedServices);

        await service.StartAsync(Token);
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (harness.Log.Entries.All(e => e.Level != LogLevel.Critical))
            {
                Assert.True(DateTime.UtcNow < deadline, "The broken chain was not logged.");
                await Task.Delay(100, Token);
            }
        }
        finally
        {
            await service.StopAsync(Token);
        }

        Assert.Equal(1L, await CountAsync(harness, MovedPartition));
    }

    private static Task<long> CountAsync(AuditHarness harness, string table) =>
        harness.Database.ScalarAsync<long>($"SELECT count(*) FROM {table}");
}
