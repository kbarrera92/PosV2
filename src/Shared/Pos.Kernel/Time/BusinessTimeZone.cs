using System.Diagnostics.CodeAnalysis;
using Pos.Kernel.Results;

namespace Pos.Kernel.Time;

/// <summary>The company time zone, identified by its IANA id on every operating system (D167).</summary>
public sealed class BusinessTimeZone
{
    public const string InvalidId = "time_zone.invalid";

    private BusinessTimeZone(string id, TimeZoneInfo info)
    {
        Id = id;
        Info = info;
    }

    public string Id { get; }

    internal TimeZoneInfo Info { get; }

    public static Result<BusinessTimeZone> Parse(string? ianaId)
    {
        if (TryFind(ianaId, out var info))
        {
            return Result.Success(new BusinessTimeZone(ianaId, info));
        }

        var args = new Dictionary<string, string> { ["id"] = ianaId ?? string.Empty };
        return Result.Failure<BusinessTimeZone>(new Error(InvalidId, args));
    }

    // The same ids must be accepted on every system. Windows also resolves its own ids and ignores
    // casing; Linux does neither. The ICU mapping to a Windows id is exact, so it filters both.
    private static bool TryFind([NotNullWhen(true)] string? id, [NotNullWhen(true)] out TimeZoneInfo? info)
    {
        info = null;
        return !string.IsNullOrWhiteSpace(id)
            && TimeZoneInfo.TryFindSystemTimeZoneById(id, out info)
            && info.HasIanaId
            && TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out _);
    }
}
