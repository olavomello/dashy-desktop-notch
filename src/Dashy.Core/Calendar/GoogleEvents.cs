using System.Globalization;
using System.Text.Json;

namespace Dashy.Core.Calendar;

/// <summary>One page of the answer of the Google Calendar API.</summary>
/// <param name="Skipped">Events that could not be understood.</param>
/// <param name="NextPage">Asks for the next page. Null on the last one.</param>
public sealed record GoogleEvents(IReadOnlyList<CalendarEvent> Events, int Skipped, string? NextPage)
{
    /// <summary>The only fields to ask for.</summary>
    public const string Fields =
        "nextPageToken,items(status,summary,location,description,start(date,dateTime),end(date,dateTime),hangoutLink,conferenceData/entryPoints/uri)";

    /// <param name="zone">Where the reader is, since whole-day events have no time zone.</param>
    /// <exception cref="JsonException">The text is not an answer of the API.</exception>
    public static GoogleEvents Parse(string json, TimeZoneInfo zone)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Unexpected content.");
        }

        var events = new List<CalendarEvent>();
        var skipped = 0;
        if (document.RootElement.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in items.EnumerateArray().Where(item => Text(item, "status") != "cancelled"))
            {
                if (Read(item, zone) is { } read)
                {
                    events.Add(read);
                }
                else
                {
                    skipped++;
                }
            }
        }

        return new GoogleEvents(events, skipped, Text(document.RootElement, "nextPageToken") is { Length: > 0 } next ? next : null);
    }

    private static CalendarEvent? Read(JsonElement item, TimeZoneInfo zone)
    {
        if (Time(item, "start", zone) is not { } start || Time(item, "end", zone) is not { } end || end.At < start.At)
        {
            return null;
        }

        var link = MeetingLink.Find(
            [Text(item, "hangoutLink"), .. ConferenceLinks(item), Text(item, "location"), Text(item, "description")]);
        return new CalendarEvent(Text(item, "summary"), start.At, end.At, start.IsDay, link);
    }

    private static (DateTimeOffset At, bool IsDay)? Time(JsonElement item, string name, TimeZoneInfo zone)
    {
        if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty(name, out var time))
        {
            return null;
        }

        if (DateTimeOffset.TryParse(Text(time, "dateTime"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var moment))
        {
            return (moment, false);
        }

        return DateOnly.TryParseExact(Text(time, "date"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? (Midnight(day, zone), true)
            : null;
    }

    private static DateTimeOffset Midnight(DateOnly day, TimeZoneInfo zone)
    {
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(midnight, zone.GetUtcOffset(midnight));
    }

    private static IEnumerable<string> ConferenceLinks(JsonElement item) =>
        item.TryGetProperty("conferenceData", out var conference)
        && conference.ValueKind == JsonValueKind.Object
        && conference.TryGetProperty("entryPoints", out var entries)
        && entries.ValueKind == JsonValueKind.Array
            ? entries.EnumerateArray().Select(entry => Text(entry, "uri"))
            : [];

    private static string Text(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : "";
}
