using System.Text.RegularExpressions;
using System.Xml;

namespace Dashy.Core.Calendar;

/// <summary>A calendar read from iCal text. The text comes from outside, so one bad event never spoils the others.</summary>
public sealed class IcsCalendar
{
    private const int MaxEvents = 50_000;

    private readonly List<IcsEvent> _events = [];

    private IcsCalendar()
    {
    }

    /// <summary>Events that were left out because they could not be understood.</summary>
    public int SkippedEvents { get; private set; }

    /// <exception cref="FormatException">The text is not a calendar.</exception>
    public static IcsCalendar Parse(string text, CancellationToken cancel)
    {
        var calendar = new IcsCalendar();
        var isCalendar = false;
        var components = new Stack<string>();
        var properties = new List<IcsProperty>();
        foreach (var property in IcsProperty.ReadAll(text))
        {
            cancel.ThrowIfCancellationRequested();
            var name = property.Value.Trim().ToUpperInvariant();
            switch (property.Name)
            {
                case "BEGIN":
                    isCalendar |= name == "VCALENDAR";
                    components.Push(name);
                    break;
                case "END":
                    if (components.TryPop(out var ended) && ended == "VEVENT")
                    {
                        calendar.Add(properties);
                        properties.Clear();
                    }

                    break;
                default:
                    // Properties of inner parts, such as alarms, do not belong to the event.
                    if (components.TryPeek(out var current) && current == "VEVENT")
                    {
                        properties.Add(property);
                    }

                    break;
            }
        }

        return isCalendar ? calendar : throw new FormatException("The text is not a calendar.");
    }

    /// <summary>Occurrences that overlap the period, in order.</summary>
    /// <param name="readerZone">Time zone of all-day events and of times without their own.</param>
    public IReadOnlyList<CalendarEvent> Between(
        DateTimeOffset from, DateTimeOffset to, TimeZoneInfo readerZone, CancellationToken cancel)
    {
        var replaced = _events
            .Where(e => e.Replaces is not null)
            .Select(e => (e.Uid, e.Replaces!.ToInstant(readerZone)))
            .ToHashSet();
        var found = new List<CalendarEvent>();
        foreach (var item in _events.Where(e => !e.IsCancelled))
        {
            foreach (var start in item.Replaces is null ? Starts(item, to, readerZone, cancel) : [item.Start])
            {
                var instant = start.ToInstant(readerZone);
                var end = EndOf(item, start, readerZone);
                var isInside = instant < to && (end > from || (end == instant && instant >= from));
                if (isInside && (item.Replaces is not null || !replaced.Contains((item.Uid, instant))))
                {
                    found.Add(new CalendarEvent(item.Title, instant, end, start.IsDate, item.JoinLink));
                }
            }
        }

        return [.. found.OrderBy(e => e.Start).ThenByDescending(e => e.IsAllDay).ThenBy(e => e.Title, StringComparer.CurrentCulture)];
    }

    private static IEnumerable<IcsTime> Starts(IcsEvent item, DateTimeOffset to, TimeZoneInfo readerZone, CancellationToken cancel)
    {
        var starts = item.Rule is null ? [item.Start] : Repeat(item, item.Rule, to, readerZone, cancel);
        return starts
            .Concat(item.ExtraDates)
            .DistinctBy(s => s.ToInstant(readerZone))
            .Where(s => !item.ExcludedDates.Any(x => x.IsDate ? x.Local == s.Local.Date : x.ToInstant(readerZone) == s.ToInstant(readerZone)));
    }

    private static IEnumerable<IcsTime> Repeat(
        IcsEvent item, RecurrenceRule rule, DateTimeOffset to, TimeZoneInfo readerZone, CancellationToken cancel)
    {
        // A day of margin covers the difference between any two time zones.
        var last = to.UtcDateTime.AddDays(1);
        var count = 0;
        foreach (var local in rule.Expand(item.Start.Local, last, cancel))
        {
            var start = item.Start with { Local = local };
            var isOver = rule.Count is { } limit && count >= limit;
            var isLate = rule.Until is { } until
                && (until.IsDate ? local.Date > until.Local : start.ToInstant(readerZone) > (until with { Zone = until.Zone ?? item.Start.Zone }).ToInstant(readerZone));
            if (isOver || isLate || local > last)
            {
                yield break;
            }

            count++;
            yield return start;
        }
    }

    private static DateTimeOffset EndOf(IcsEvent item, IcsTime start, TimeZoneInfo readerZone)
    {
        // Whole days follow the calendar, since a day may have 23 or 25 hours.
        if (start.IsDate)
        {
            var days = item.End is { } lastDay ? (lastDay.Local - item.Start.Local).Days : item.Duration?.Days ?? 1;
            return (start with { Local = start.Local.AddDays(Math.Clamp(days, 1, 3660)) }).ToInstant(readerZone);
        }

        var duration = item.End is { } end
            ? end.ToInstant(readerZone) - item.Start.ToInstant(readerZone)
            : item.Duration ?? TimeSpan.Zero;
        return start.ToInstant(readerZone) + (duration > TimeSpan.Zero ? duration : TimeSpan.Zero);
    }

    private void Add(List<IcsProperty> properties)
    {
        if (_events.Count >= MaxEvents)
        {
            SkippedEvents++;
            return;
        }

        try
        {
            _events.Add(Create(properties));
        }
        catch (FormatException)
        {
            SkippedEvents++;
        }
    }

    private static IcsEvent Create(List<IcsProperty> properties)
    {
        var start = Find("DTSTART") ?? throw new FormatException("The event has no start.");
        return new IcsEvent
        {
            Uid = Find("UID")?.Value ?? "",
            Title = Text("SUMMARY").ReplaceLineEndings(" ").Trim(),
            Start = TimeOf(start, start.Value),
            End = Find("DTEND") is { } end ? TimeOf(end, end.Value) : null,
            Duration = Find("DURATION") is { } duration ? ParseDuration(duration.Value) : null,
            Rule = Find("RRULE") is { } rule ? RecurrenceRule.Parse(rule.Value) : null,
            ExtraDates = Times("RDATE"),
            ExcludedDates = Times("EXDATE"),
            Replaces = Find("RECURRENCE-ID") is { } replaces ? TimeOf(replaces, replaces.Value) : null,
            IsCancelled = string.Equals(Find("STATUS")?.Value, "CANCELLED", StringComparison.OrdinalIgnoreCase),
            JoinLink = MeetingLink.Find(Text("X-GOOGLE-CONFERENCE"), Text("LOCATION"), Text("DESCRIPTION"), Text("URL")),
        };

        IcsProperty? Find(string name) => properties.Find(p => p.Name == name);

        string Text(string name) => IcsProperty.Unescape(Find(name)?.Value ?? "");

        List<IcsTime> Times(string name) =>
            [.. properties.Where(p => p.Name == name).SelectMany(p => p.Value.Split(',').Select(v => TimeOf(p, v)))];
    }

    private static IcsTime TimeOf(IcsProperty property, string value) =>
        IcsTime.Parse(value.Trim(), property.Parameters.GetValueOrDefault("TZID"));

    private static TimeSpan ParseDuration(string value)
    {
        // Weeks are the only part the standard .NET reader does not know.
        var weeks = Regex.Match(value, @"^\+?P(\d{1,3})W$", RegexOptions.CultureInvariant);
        if (weeks.Success)
        {
            return TimeSpan.FromDays(7 * int.Parse(weeks.Groups[1].ValueSpan, System.Globalization.CultureInfo.InvariantCulture));
        }

        try
        {
            var duration = XmlConvert.ToTimeSpan(value.TrimStart('+'));
            return duration.Duration() < TimeSpan.FromDays(3660) ? duration : throw new FormatException("Duration out of range.");
        }
        catch (OverflowException e)
        {
            throw new FormatException("Duration out of range.", e);
        }
    }
}
