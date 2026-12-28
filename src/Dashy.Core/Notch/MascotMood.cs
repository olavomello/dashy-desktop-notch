using Dashy.Core.Focus;

namespace Dashy.Core.Notch;

/// <summary>Faces of the mascot, as in its visual guide.</summary>
public enum MascotMood
{
    Neutral,
    Thinking,
    Focused,
    Celebrating,
    Alert,
    Sleeping,
    Listening,
    Confused,
    Ready,
    Urgent,
    Exhausted,
    Music,
    Action,
    Timer,
    Angry,
    Updating,
    Calendar,
    FocusedWithMusic,
    Searching,
}

/// <summary>Decides which face fits what is going on.</summary>
public static class MascotMoods
{
    public static readonly TimeSpan LastStretch = TimeSpan.FromMinutes(1);
    public const int ManyTasks = 10;

    /// <summary>What matters most comes first.</summary>
    private static readonly MascotMood[] Priority =
    [
        MascotMood.Updating, MascotMood.Listening, MascotMood.Urgent, MascotMood.Celebrating, MascotMood.Alert, MascotMood.Focused, MascotMood.Searching,
        MascotMood.Timer, MascotMood.Thinking, MascotMood.Music, MascotMood.Sleeping, MascotMood.Confused, MascotMood.Exhausted,
    ];

    /// <summary>One face for everything that is going on at once.</summary>
    public static MascotMood Choose(IReadOnlyCollection<MascotMood> moods) =>
        Priority.FirstOrDefault(moods.Contains, MascotMood.Neutral) switch
        {
            MascotMood.Focused when moods.Contains(MascotMood.Music) => MascotMood.FocusedWithMusic,
            var mood => mood,
        };

    /// <summary>Null when the timer and the tasks ask for no special face.</summary>
    public static MascotMood? Of(FocusState timer, TimeSpan remaining, int openTasks) => timer.Phase switch
    {
        FocusPhase.Finished => timer.Kind == FocusKind.Focus ? MascotMood.Celebrating : MascotMood.Alert,
        FocusPhase.Running when timer.Kind is FocusKind.ShortBreak or FocusKind.LongBreak => MascotMood.Sleeping,
        FocusPhase.Running when remaining <= LastStretch => MascotMood.Urgent,
        FocusPhase.Running => timer.Kind == FocusKind.Focus ? MascotMood.Focused : MascotMood.Timer,
        _ => openTasks >= ManyTasks ? MascotMood.Exhausted : null,
    };

    /// <summary>How it reacts to a change in the tasks. Null when there is nothing to react to.</summary>
    public static MascotMood? Of(TaskData before, TaskData after)
    {
        var finished = after.Items.Count(t => t.IsDone) - before.Items.Count(t => t.IsDone);
        var added = after.Items.Count - before.Items.Count;
        return added > 0 ? MascotMood.Ready : added == 0 && finished > 0 ? MascotMood.Celebrating : null;
    }
}
