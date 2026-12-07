using System.Buffers.Binary;
using Microsoft.Extensions.Time.Testing;
using Pos.Kernel.Ids;

namespace Pos.Kernel.Tests;

public class UuidV7GeneratorTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void NewId_Always_IsVersion7Rfc9562()
    {
        var id = new UuidV7Generator(_clock).NewId();

        Assert.Equal(7, id.Version);
        Assert.Equal(0b10, id.ToByteArray(bigEndian: true)[8] >> 6);
    }

    [Fact]
    public void NewId_Always_EmbedsTheClockTime()
    {
        var id = new UuidV7Generator(_clock).NewId();

        var bytes = id.ToByteArray(bigEndian: true);
        var milliseconds = (long)(BinaryPrimitives.ReadUInt64BigEndian(bytes) >> 16);

        Assert.Equal(_clock.GetUtcNow().ToUnixTimeMilliseconds(), milliseconds);
    }

    [Fact]
    public void NewId_LaterMillisecond_SortsAfter()
    {
        var generator = new UuidV7Generator(_clock);
        var first = generator.NewId();
        _clock.Advance(TimeSpan.FromMilliseconds(1));

        var second = generator.NewId();

        // Byte order, which is how PostgreSQL sorts uuid columns.
        var order = second.ToByteArray(bigEndian: true).AsSpan().SequenceCompareTo(first.ToByteArray(bigEndian: true));
        Assert.True(order > 0);
    }

    [Fact]
    public void NewId_SameMillisecond_DoesNotRepeat()
    {
        var generator = new UuidV7Generator(_clock);

        var ids = Enumerable.Range(0, 10_000).Select(_ => generator.NewId()).ToHashSet();

        Assert.Equal(10_000, ids.Count);
    }
}
