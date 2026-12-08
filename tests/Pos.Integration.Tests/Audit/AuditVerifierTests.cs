using Pos.Audit.Contracts;

namespace Pos.Integration.Tests.Audit;

public class AuditVerifierTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static AuditRecord Record(string action = "user.update") =>
        new(action, "user", null) { After = new { Name = "Ana" } };

    [Fact]
    public async Task VerifyAsync_NoEntries_FindsNothing()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        var verification = await harness.VerifyAsync();

        Assert.Equal(0L, verification.Entries);
        Assert.Empty(verification.Breaks);
    }

    [Fact]
    public async Task VerifyAsync_UntouchedChains_FindsNothing()
    {
        await using var harness = await ThreeEntriesAsync();
        harness.Node.NodeId = Guid.CreateVersion7();
        await harness.WriteAsync(Record());

        var verification = await harness.VerifyAsync();

        Assert.Equal(4L, verification.Entries);
        Assert.Empty(verification.Breaks);
    }

    // The owner can rewrite history; each way of doing it must show.
    [Theory]
    [InlineData("UPDATE audit.entry SET reason = 'x' WHERE seq = 2", 2L, ChainFault.ContentAltered)]
    [InlineData("""UPDATE audit.entry SET after = '{"name": "Eva"}' WHERE seq = 2""", 2L, ChainFault.ContentAltered)]
    [InlineData("UPDATE audit.entry SET prev_hash = sha256('x') WHERE seq = 2", 2L, ChainFault.PreviousHashMismatch)]
    [InlineData("UPDATE audit.entry SET hash = sha256('x') WHERE seq = 2", 2L, ChainFault.ContentAltered)]
    [InlineData("DELETE FROM audit.entry WHERE seq = 2", 3L, ChainFault.SequenceBroken)]
    [InlineData("DELETE FROM audit.entry WHERE seq = 1", 2L, ChainFault.SequenceBroken)]
    public async Task VerifyAsync_TamperedChain_ReportsTheFirstBrokenEntry(string sql, long seq, ChainFault fault)
    {
        await using var harness = await ThreeEntriesAsync();

        await harness.Database.AsOwnerAsync(sql);

        var broken = Assert.Single((await harness.VerifyAsync()).Breaks);
        Assert.Equal((harness.Node.NodeId, seq, fault), (broken.NodeId, broken.Seq, broken.Fault));
    }

    [Fact]
    public async Task VerifyAsync_RepeatedPosition_IsReported()
    {
        await using var harness = await ThreeEntriesAsync();

        await harness.Database.AsOwnerAsync(
            """
            ALTER TABLE audit.entry DISABLE TRIGGER check_chain;
            INSERT INTO audit.entry
            SELECT uuidv7(), business_date, occurred_at, node_id, seq, user_id, authorized_by, 'forged',
                   entity_type, entity_id, before, after, reason, device, prev_hash, hash
            FROM audit.entry WHERE seq = 3
            """);

        // Which of the two is read first is not defined, so neither is the kind of fault.
        Assert.Equal(3L, Assert.Single((await harness.VerifyAsync()).Breaks).Seq);
    }

    [Fact]
    public async Task VerifyAsync_OneBrokenChain_StillChecksTheOthers()
    {
        await using var harness = await ThreeEntriesAsync();
        var first = harness.Node.NodeId;
        harness.Node.NodeId = new Guid("ffffffff-0000-7000-8000-000000000000");
        await harness.WriteAsync(Record());

        await harness.Database.AsOwnerAsync("UPDATE audit.entry SET reason = 'x' WHERE seq = 1");

        var breaks = (await harness.VerifyAsync()).Breaks;
        Assert.Equal([first, harness.Node.NodeId], breaks.Select(b => b.NodeId));
    }

    private async Task<AuditHarness> ThreeEntriesAsync()
    {
        var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record("first"));
        await harness.WriteAsync(Record("second"));
        await harness.WriteAsync(Record("third"));
        return harness;
    }
}
