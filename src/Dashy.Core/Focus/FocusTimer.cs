namespace Dashy.Core.Focus;

/// <summary>
/// Pomodoro and one-off timer. It never counts by itself: the time left always comes from the end time,
/// and <see cref="Refresh"/> notices the end. Call it from one thread.
/// </summary>
public sealed class FocusTimer
{
    private const int FocusPerLongBreak = 4;

    private readonly TimeProvider _time;

    public FocusTimer(TimeProvider time, FocusState initial)
    {
        (_time, State) = (time, initial);
        Refresh();
    }

    public event EventHandler? Changed;

    /// <summary>Raised when the time runs out while the app is open.</summary>
    public event EventHandler? Finished;

    public FocusState State { get; private set; }

    /// <summary>Never more than the duration, even if the system clock is set back.</summary>
    public TimeSpan Remaining => State.Phase switch
    {
        FocusPhase.Running => Clamp(State.EndsAt - _time.GetUtcNow()),
        FocusPhase.Paused => Clamp(State.Remaining),
        _ => TimeSpan.Zero,
    };

    /// <summary>What to offer after the current period.</summary>
    public FocusKind Next => State.Kind != FocusKind.Focus ? FocusKind.Focus
        : State.CompletedFocus >= FocusPerLongBreak ? FocusKind.LongBreak
        : FocusKind.ShortBreak;

    public static TimeSpan DurationOf(FocusKind kind) => kind switch
    {
        FocusKind.Focus => TimeSpan.FromMinutes(25),
        FocusKind.ShortBreak => TimeSpan.FromMinutes(5),
        FocusKind.LongBreak => TimeSpan.FromMinutes(15),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A custom timer has no fixed duration."),
    };

    public void Start(FocusKind kind) => Start(kind, DurationOf(kind));

    public void StartCustom(TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(duration, FocusState.Longest);
        Start(FocusKind.Custom, duration);
    }

    public void Pause()
    {
        if (State.Phase == FocusPhase.Running)
        {
            Set(State with { Phase = FocusPhase.Paused, Remaining = Remaining });
        }
    }

    public void Resume()
    {
        if (State.Phase == FocusPhase.Paused)
        {
            Set(State with { Phase = FocusPhase.Running, EndsAt = _time.GetUtcNow() + Remaining });
        }
    }

    /// <summary>Stops the timer, or dismisses one that finished.</summary>
    public void Clear() => Set(State with { Phase = FocusPhase.Idle });

    public void Refresh()
    {
        if (State.Phase != FocusPhase.Running || _time.GetUtcNow() < State.EndsAt)
        {
            return;
        }

        Set(State with
        {
            Phase = FocusPhase.Finished,
            CompletedFocus = State.Kind switch
            {
                FocusKind.Focus => State.CompletedFocus + 1,
                FocusKind.LongBreak => 0,
                _ => State.CompletedFocus,
            },
        });
        Finished?.Invoke(this, EventArgs.Empty);
    }

    private void Start(FocusKind kind, TimeSpan duration) => Set(State with
    {
        Phase = FocusPhase.Running,
        Kind = kind,
        Duration = duration,
        EndsAt = _time.GetUtcNow() + duration,
    });

    private TimeSpan Clamp(TimeSpan remaining) =>
        remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining > State.Duration ? State.Duration : remaining;

    private void Set(FocusState state)
    {
        State = state;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
