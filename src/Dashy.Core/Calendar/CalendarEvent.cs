namespace Dashy.Core.Calendar;

/// <summary>One occurrence, ready to show. The content comes from outside, so treat it as plain text.</summary>
/// <param name="JoinLink">Always https and always a known meeting service. Null when the event has none.</param>
public sealed record CalendarEvent(string Title, DateTimeOffset Start, DateTimeOffset End, bool IsAllDay, Uri? JoinLink);
