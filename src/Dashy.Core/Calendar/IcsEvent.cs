namespace Dashy.Core.Calendar;

/// <summary>An event as written in the calendar, before its repetitions are worked out.</summary>
internal sealed record IcsEvent
{
    public string Uid { get; init; } = "";

    public string Title { get; init; } = "";

    public required IcsTime Start { get; init; }

    public IcsTime? End { get; init; }

    public TimeSpan? Duration { get; init; }

    public RecurrenceRule? Rule { get; init; }

    public IReadOnlyList<IcsTime> ExtraDates { get; init; } = [];

    public IReadOnlyList<IcsTime> ExcludedDates { get; init; } = [];

    /// <summary>Set when this event replaces one occurrence of a repeated event.</summary>
    public IcsTime? Replaces { get; init; }

    public bool IsCancelled { get; init; }

    public Uri? JoinLink { get; init; }
}
