namespace Dashy.Core.Notch;

public static class ActivityResolver
{
    /// <summary>Only one activity is shown at a time: the most urgent one. Null when there is none.</summary>
    public static ModuleKind? Resolve(bool isAgentAsking, bool isMeetingClose, bool isTimerActive, bool isMusicPlaying) =>
        isAgentAsking ? ModuleKind.Agents
        : isMeetingClose ? ModuleKind.Calendar
        : isTimerActive ? ModuleKind.Focus
        : isMusicPlaying ? ModuleKind.Music
        : null;
}
