using System.Globalization;

namespace Pos.Audit.Tests;

public class AuditHashTests
{
    // SHA-256 of 32 zero bytes followed by the canonical text, computed outside this code. If this
    // vector changes, every chain already written stops verifying.
    private const string PinnedHash = "207b16a0a408d8847dac5635378af1db433142a762e078f1ce2f33fcd933aeac";

    private static readonly DateTimeOffset Instant =
        new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero).AddTicks(1_234_560);

    [Fact]
    public void Compute_KnownEntry_MatchesThePinnedVector()
    {
        Assert.Equal(PinnedHash, Hash(Entry()));
    }

    [Fact]
    public void Compute_TextWithEscapedCharacters_MatchesThePinnedVector()
    {
        Assert.Equal("f98b11da225ccce3d3f7add2b5383b686ca60f108e63d750a17f214da4891198", Hash(Entry(after: """{"t":"Ñ<&+\/\n"}""")));
    }

    // Walks the properties, so a column added without covering it in the hash fails here.
    [Fact]
    public void Compute_AnyFieldChanged_GivesAnotherHash()
    {
        var fields = typeof(AuditEntry).GetProperties().Where(p => p.Name != nameof(AuditEntry.Hash));

        Assert.All(fields, field =>
        {
            var entry = Entry();
            object changed = field.GetValue(entry) switch
            {
                DateOnly date => date.AddDays(1),
                DateTimeOffset instant => instant.AddTicks(TimeSpan.TicksPerMicrosecond),
                long number => number + 1,
                byte[] => Enumerable.Repeat((byte)1, 32).ToArray(),
                string text when field.Name == nameof(AuditEntry.After) => text.Replace('x', 'y'),
                string text => text + "x",
                _ when field.PropertyType == typeof(string) => "1",
                _ => Guid.CreateVersion7(),
            };

            field.SetValue(entry, changed);

            Assert.NotEqual(PinnedHash, Hash(entry));
        });
    }

    [Theory]
    [InlineData("""{"b":"x","a":[1.5,0,true,null]}""")]
    [InlineData("""{ "a": [15e-1, 0.00, true, null], "b": "x" }""")]
    [InlineData("""{"b":"ignored","a":[0.150E+1,-0,true,null],"b":"x"}""")]
    public void Compute_SameJsonWrittenDifferently_GivesTheSameHash(string after)
    {
        Assert.Equal(PinnedHash, Hash(Entry(after: after)));
    }

    [Fact]
    public void Compute_SameInstantInAnotherOffset_GivesTheSameHash()
    {
        Assert.Equal(PinnedHash, Hash(Entry(occurredAt: Instant.ToOffset(TimeSpan.FromHours(-6)))));
    }

    [Theory]
    [InlineData("""{"b":"x","a":[0,1.5,true,null]}""")]
    [InlineData("""{"b":"x","a":[1.5,0,true]}""")]
    [InlineData("""{"b":"X","a":[1.5,0,true,null]}""")]
    [InlineData("""{"b":"x","a":["1.5",0,true,null]}""")]
    [InlineData("""{"b":"x","a":[-1.5,0,true,null]}""")]
    [InlineData("""{"b":"x","a":[15,0,true,null]}""")]
    public void Compute_DifferentJson_GivesAnotherHash(string after)
    {
        Assert.NotEqual(PinnedHash, Hash(Entry(after: after)));
    }

    [Fact]
    public void Compute_AnotherPreviousHash_GivesAnotherHash()
    {
        var previous = new byte[32];
        previous[0] = 1;

        Assert.NotEqual(PinnedHash, Hash(Entry(prevHash: previous)));
    }

    [Fact]
    public void Compute_UnderAnotherCulture_GivesTheSameHash()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            Assert.Equal(PinnedHash, Hash(Entry()));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    private static string Hash(AuditEntry entry) => Convert.ToHexStringLower(AuditHash.Compute(entry));

    private static AuditEntry Entry(
        string after = """{"b":"x","a":[1.50,-0,true,null]}""",
        DateTimeOffset? occurredAt = null,
        byte[]? prevHash = null) => new()
        {
            Id = new Guid("0197a000-0000-7000-8000-000000000001"),
            BusinessDate = new DateOnly(2026, 3, 3),
            OccurredAt = occurredAt ?? Instant,
            NodeId = new Guid("0197a000-0000-7000-8000-000000000002"),
            Seq = 7,
            UserId = new Guid("0197a000-0000-7000-8000-000000000003"),
            Action = "user.update",
            EntityType = "user",
            After = after,
            Reason = "Correccion",
            PrevHash = prevHash ?? new byte[32],
        };
}
