using System.Globalization;

namespace Dashy.Core.Calendar;

/// <summary>A date or a time as written in the calendar. Recurrence works on this local time, not on the instant.</summary>
/// <param name="Local">The time on the wall clock of <paramref name="Zone"/>.</param>
/// <param name="Zone">Null for all-day dates and for times that follow the reader's own time zone.</param>
/// <param name="IsDate">True for all-day events.</param>
internal sealed record IcsTime(DateTime Local, TimeZoneInfo? Zone, bool IsDate)
{
    /// <exception cref="FormatException">The value is not a date, or its time zone is unknown.</exception>
    public static IcsTime Parse(string value, string? zoneId)
    {
        if (value.Length == 8)
        {
            return new(ParseExact(value, "yyyyMMdd"), null, IsDate: true);
        }

        if (value.EndsWith('Z'))
        {
            return new(ParseExact(value[..^1], "yyyyMMdd'T'HHmmss"), TimeZoneInfo.Utc, IsDate: false);
        }

        var local = ParseExact(value, "yyyyMMdd'T'HHmmss");
        if (zoneId is null)
        {
            return new(local, null, IsDate: false);
        }

        // Showing a wrong time is worse than leaving the event out.
        return TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone)
            ? new(local, zone, IsDate: false)
            : throw new FormatException("Unknown time zone.");
    }

    public DateTimeOffset ToInstant(TimeZoneInfo readerZone) => ToInstant(Local, Zone ?? readerZone);

    private static DateTimeOffset ToInstant(DateTime local, TimeZoneInfo zone)
    {
        // Clocks go forward: the time does not exist, so keep the offset from before the change.
        // Clocks go back: the time happens twice, and the first one counts.
        var offset = zone.IsInvalidTime(local) ? zone.GetUtcOffset(local.AddDays(-1))
            : zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max()
            : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset);
    }

    private static DateTime ParseExact(string value, string format)
    {
        var time = DateTime.ParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None);

        // The extremes would overflow when an offset or a duration is applied.
        return time.Year is > 1800 and < 9000 ? time : throw new FormatException("Date out of range.");
    }
}
