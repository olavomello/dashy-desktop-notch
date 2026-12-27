namespace Dashy.Windows.AppWindows;

/// <summary>Decides which windows are apps the user is looking at.</summary>
internal static class WindowFilter
{
    internal const uint TransparentStyle = 0x20;
    internal const uint ToolWindowStyle = 0x80;
    internal const uint LayeredStyle = 0x80000;
    internal const uint NoActivateStyle = 0x08000000;

    private const uint IgnoredStyles = TransparentStyle | ToolWindowStyle | NoActivateStyle;

    private static readonly HashSet<string> SystemClasses = new(StringComparer.Ordinal)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        // Start, search and the touch keyboard. Store apps are not affected: their top-level window has another class.
        "Windows.UI.Core.CoreWindow",
        // Alt+Tab, Task View and snap suggestions.
        "XamlExplorerHostIslandWindow",
        "MultitaskingViewFrame",
        "ForegroundStaging",
    };

    public static bool IsRelevant(WindowTraits window) =>
        window is { IsVisible: true, IsMinimized: false, IsCloaked: false, IsOwnProcess: false }
        && window.Alpha != 0
        && HasRelevantStyle(window.ExtendedStyle)
        && !SystemClasses.Contains(window.ClassName);

    public static bool HasRelevantStyle(uint extendedStyle) => (extendedStyle & IgnoredStyles) == 0;
}
