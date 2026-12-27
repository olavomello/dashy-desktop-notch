namespace Dashy.Core.Focus;

public enum FocusKind
{
    Focus,
    ShortBreak,
    LongBreak,
    Custom,
}

public enum FocusPhase
{
    Idle,
    Running,
    Paused,
    Finished,
}

/// <summary>What is saved about the timer. The end time makes it correct after sleep or a restart.</summary>
public sealed record FocusState
{
    public static readonly TimeSpan Longest = TimeSpan.FromHours(12);

    public FocusPhase Phase { get; init; }

    public FocusKind Kind { get; init; }

    public TimeSpan Duration { get; init; }

    /// <summary>Only while running.</summary>
    public DateTimeOffset EndsAt { get; init; }

    /// <summary>Only while paused.</summary>
    public TimeSpan Remaining { get; init; }

    /// <summary>Focus periods finished since the last long break.</summary>
    public int CompletedFocus { get; init; }

    /// <summary>Replaces values that a hand-edited file could make unusable.</summary>
    public FocusState Sanitize()
    {
        var isValid = Enum.IsDefined(Phase) && Enum.IsDefined(Kind)
            && (Phase == FocusPhase.Idle || (Duration > TimeSpan.Zero && Duration <= Longest));
        return isValid
            ? this with { CompletedFocus = Math.Max(0, CompletedFocus), Remaining = Remaining < TimeSpan.Zero ? TimeSpan.Zero : Remaining }
            : new FocusState();
    }
}
