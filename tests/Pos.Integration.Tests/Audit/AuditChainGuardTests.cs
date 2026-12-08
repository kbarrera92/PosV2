using Npgsql;
using Pos.Audit.Contracts;

namespace Pos.Integration.Tests.Audit;

public class AuditChainGuardTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string Head = "(SELECT hash FROM audit.entry ORDER BY seq DESC LIMIT 1)";

    private const string Zeros = "decode(repeat('00', 32), 'hex')";

    private static AuditRecord Record() => new("user.update", "user", null);

    [Theory]
    [InlineData("audit.entry", 2, Head)]
    [InlineData("audit.entry", 1, Zeros)]
    [InlineData("audit.entry", 4, Head)]
    [InlineData("audit.entry", 3, Zeros)]
    [InlineData("audit.entry_default", 2, Head)]
    public async Task Insert_NotContinuingTheChain_IsRejected(string table, int seq, string previous)
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record());
        await harness.WriteAsync(Record());

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => harness.Database.AsAppAsync(Insert(harness, table, seq, previous)));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    // The trigger checks the order, not the content: the verifier finds the forged hash.
    [Fact]
    public async Task Insert_ContinuingTheChainWithAForgedHash_IsFoundByTheVerifier()
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);
        await harness.WriteAsync(Record());

        await harness.Database.AsAppAsync(Insert(harness, "audit.entry", 2, Head));

        var broken = Assert.Single((await harness.VerifyAsync()).Breaks);
        Assert.Equal((2L, ChainFault.ContentAltered), (broken.Seq, broken.Fault));
    }

    [Theory]
    [InlineData("REPEATABLE READ")]
    [InlineData("SERIALIZABLE")]
    public async Task Insert_AtAStricterIsolation_IsRejected(string isolation)
    {
        await using var harness = await AuditHarness.CreateAsync(postgres);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => harness.Database.AsAppAsync(
            $"BEGIN ISOLATION LEVEL {isolation}; {Insert(harness, "audit.entry", 1, Zeros)}; COMMIT"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    private static string Insert(AuditHarness harness, string table, int seq, string previous) =>
        $"""
        INSERT INTO {table} (id, business_date, occurred_at, node_id, seq, action, entity_type, prev_hash, hash)
        VALUES (uuidv7(), '2026-03-03', now(), '{harness.Node.NodeId}', {seq}, 'forged', 'user', {previous}, sha256('x'))
        """;
}
