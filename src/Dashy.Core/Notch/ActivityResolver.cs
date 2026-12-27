namespace Dashy.Core.Notch;

public static class ActivityResolver
{
    /// <summary>Only one activity is shown at a time: the most urgent one. Null when there is none.</summary>
    public static ModuleKind? Resolve(bool isMeetingClose, bool isTimerActive, bool isMusicPlaying) =>
        isMeetingClose ? ModuleKind.Calendar
        : isTimerActive ? ModuleKind.Focus
        : isMusicPlaying ? ModuleKind.Music
        : null;
}
