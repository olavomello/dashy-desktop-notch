using System.Globalization;
using Dashy.App.Hosting;
using Dashy.Core.Calendar;

namespace Dashy.App.Modules;

/// <summary>How events are described to the user.</summary>
internal static class EventText
{
    /// <summary>Time left until the start, or how it stands now.</summary>
    public static string Countdown(CalendarEvent item, DateTimeOffset now)
    {
        var left = item.Start - now;
        return left <= TimeSpan.Zero ? Strings.EventNow
            : left < TimeSpan.FromHours(1) ? string.Format(CultureInfo.InvariantCulture, Strings.EventInMinutes, (int)Math.Ceiling(left.TotalMinutes))
            : string.Format(CultureInfo.InvariantCulture, Strings.EventInHours, (int)Math.Round(left.TotalHours));
    }

    /// <summary>The day, the end and, for what is near, the countdown.</summary>
    public static string Details(CalendarEvent item, DateTimeOffset now, TimeZoneInfo zone)
    {
        var start = TimeZoneInfo.ConvertTime(item.Start, zone);
        var day = Day(start.Date, TimeZoneInfo.ConvertTime(now, zone).Date);
        if (item.IsAllDay)
        {
            return $"{day}, {Strings.EventAllDay}";
        }

        var until = $"{Strings.EventUntil} {TimeZoneInfo.ConvertTime(item.End, zone).ToString("t", CultureInfo.CurrentCulture)}";
        return item.Start - now < TimeSpan.FromHours(6) ? $"{Countdown(item, now)}, {until}" : $"{day}, {until}";
    }

    public static string Time(CalendarEvent item, TimeZoneInfo zone) =>
        item.IsAllDay ? "" : TimeZoneInfo.ConvertTime(item.Start, zone).ToString("t", CultureInfo.CurrentCulture);

    /// <summary>Says how old the events are, but only when updating is not working.</summary>
    public static string? Problem(CalendarStatus status, DateTimeOffset now)
    {
        if (!status.HasFailed)
        {
            return status.SkippedEvents > 0 ? string.Format(CultureInfo.InvariantCulture, Strings.EventsSkipped, status.SkippedEvents) : null;
        }

        if (status.UpdatedAt is not { } updated)
        {
            return Strings.CalendarUnreachable;
        }

        var age = now - updated;
        return age < TimeSpan.FromHours(1)
            ? string.Format(CultureInfo.InvariantCulture, Strings.CalendarOldMinutes, Math.Max(1, (int)age.TotalMinutes))
            : string.Format(CultureInfo.InvariantCulture, Strings.CalendarOldHours, (int)age.TotalHours);
    }

    private static string Day(DateTime day, DateTime today) => (day - today).Days switch
    {
        <= 0 => Strings.Today,
        1 => Strings.Tomorrow,
        _ => day.ToString("ddd, MMM d", Strings.Culture),
    };
}
