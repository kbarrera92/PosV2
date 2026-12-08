namespace Pos.Kernel.Time;

/// <summary>The date used by reports and partitions: the date in the company time zone (D167).</summary>
public static class BusinessDate
{
    public static DateOnly From(DateTimeOffset instant, BusinessTimeZone zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone.Info).DateTime);

    public static DateOnly Today(TimeProvider clock, BusinessTimeZone zone) => From(clock.GetUtcNow(), zone);
}
