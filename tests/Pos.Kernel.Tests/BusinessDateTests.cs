using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using Pos.Kernel.Time;

namespace Pos.Kernel.Tests;

public class BusinessDateTests
{
    private static readonly BusinessTimeZone Guatemala = BusinessTimeZone.Parse("America/Guatemala").Value;

    [Fact]
    public void From_BeforeLocalMidnight_ReturnsPreviousUtcDay()
    {
        var instant = new DateTimeOffset(2026, 12, 8, 5, 59, 59, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2026, 12, 7), BusinessDate.From(instant, Guatemala));
    }

    [Fact]
    public void From_AtLocalMidnight_ReturnsNewDay()
    {
        var instant = new DateTimeOffset(2026, 12, 8, 6, 0, 0, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2026, 12, 8), BusinessDate.From(instant, Guatemala));
    }

    [Fact]
    public void From_SameInstantInAnotherZone_ReturnsThatZoneDate()
    {
        var instant = new DateTimeOffset(2026, 12, 8, 5, 30, 0, TimeSpan.Zero);
        var bogota = BusinessTimeZone.Parse("America/Bogota").Value;

        Assert.Equal(new DateOnly(2026, 12, 7), BusinessDate.From(instant, Guatemala));
        Assert.Equal(new DateOnly(2026, 12, 8), BusinessDate.From(instant, bogota));
    }

    [Fact]
    public void From_InstantWithOtherOffset_UsesTheInstantNotItsClockDate()
    {
        var instant = new DateTimeOffset(2026, 12, 8, 1, 0, 0, TimeSpan.FromHours(2));

        Assert.Equal(new DateOnly(2026, 12, 7), BusinessDate.From(instant, Guatemala));
    }

    // New York is UTC-5 in winter and UTC-4 from 2027-03-14 to 2027-11-07: a fixed offset fails here.
    [Theory]
    [InlineData("2027-03-14T04:59:59Z", "2027-03-13")]
    [InlineData("2027-03-14T05:00:00Z", "2027-03-14")]
    [InlineData("2027-03-15T03:59:59Z", "2027-03-14")]
    [InlineData("2027-03-15T04:00:00Z", "2027-03-15")]
    [InlineData("2027-11-08T04:59:59Z", "2027-11-07")]
    public void From_ZoneWithDaylightSaving_AppliesTheOffsetOfThatInstant(string instant, string expected)
    {
        var newYork = BusinessTimeZone.Parse("America/New_York").Value;
        var parsed = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        Assert.Equal(DateOnly.ParseExact(expected, "yyyy-MM-dd", CultureInfo.InvariantCulture), BusinessDate.From(parsed, newYork));
    }

    [Fact]
    public void Today_UsesTheGivenClockNotTheServerZone()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2026, 12, 31), BusinessDate.Today(clock, Guatemala));
    }
}
