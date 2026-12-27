namespace Dashy.Core.Calendar;

/// <summary>What matters now among the coming events.</summary>
public static class Agenda
{
    public static readonly TimeSpan Horizon = TimeSpan.FromDays(7);

    private static readonly TimeSpan CloseBefore = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CloseAfter = TimeSpan.FromMinutes(1);

    /// <summary>Events that have not ended yet.</summary>
    public static IEnumerable<CalendarEvent> Upcoming(IEnumerable<CalendarEvent> events, DateTimeOffset now) =>
        events.Where(e => e.End > now || e.Start >= now);

    /// <summary>The event to call attention to: about to start, or started a moment ago.</summary>
    public static CalendarEvent? Close(IEnumerable<CalendarEvent> events, DateTimeOffset now) =>
        events.FirstOrDefault(e => !e.IsAllDay && e.Start - now < CloseBefore && now - e.Start < CloseAfter);
}
