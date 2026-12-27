using Dashy.Core.Platform;

namespace Dashy.Windows.AppWindows;

/// <summary>
/// Decides how much other apps cover each monitor. The highest maximized or fullscreen window that is still partly
/// visible decides. Smaller windows on top change nothing, unless together they hide it completely.
/// </summary>
internal static class CoverageRules
{
    /// <param name="windows">Relevant windows, highest first.</param>
    public static IReadOnlyDictionary<string, WindowCoverage> Resolve(
        IReadOnlyList<MonitorInfo> monitors, IReadOnlyList<TopLevelWindow> windows)
    {
        var coverage = new Dictionary<string, WindowCoverage>();
        foreach (var monitor in monitors)
        {
            coverage[monitor.Id] = ForMonitor(monitor, monitors, windows);
        }

        return coverage;
    }

    /// <summary>A monitor missing from one side counts as not covered.</summary>
    public static bool AreEqual(
        IReadOnlyDictionary<string, WindowCoverage> first, IReadOnlyDictionary<string, WindowCoverage> second) =>
        first.Keys.Union(second.Keys).All(id => first.GetValueOrDefault(id) == second.GetValueOrDefault(id));

    private static WindowCoverage ForMonitor(
        MonitorInfo monitor, IReadOnlyList<MonitorInfo> monitors, IReadOnlyList<TopLevelWindow> windows)
    {
        var higher = new List<ScreenRect>();
        foreach (var window in windows)
        {
            var coverage = Classify(window, monitor, monitors);
            // The work area is enough: the taskbar may cover the rest, even of a fullscreen window left behind.
            if (coverage != WindowCoverage.None
                && ScreenGeometry.HasVisiblePart(
                    ScreenGeometry.Intersect(window.Bounds, monitor.WorkArea), higher))
            {
                return coverage;
            }

            if (window.HidesWhatIsBehind)
            {
                higher.Add(window.Bounds);
            }
        }

        return WindowCoverage.None;
    }

    private static WindowCoverage Classify(
        TopLevelWindow window, MonitorInfo monitor, IReadOnlyList<MonitorInfo> monitors)
    {
        // Browsers and players may stay maximized in fullscreen but drop the caption. A maximized window with a
        // caption can also fill the whole monitor, when the taskbar hides itself, and is still a normal window.
        var isNormalMaximized = window.IsMaximized && window.HasCaption;
        if (!isNormalMaximized && ScreenGeometry.Contains(window.Bounds, monitor.Bounds))
        {
            return WindowCoverage.Fullscreen;
        }

        return window.IsMaximized && IsMainMonitor(window.Bounds, monitor, monitors)
            ? WindowCoverage.Maximized
            : WindowCoverage.None;
    }

    /// <summary>A maximized window belongs to one monitor, even if its border reaches the next one.</summary>
    private static bool IsMainMonitor(ScreenRect window, MonitorInfo monitor, IReadOnlyList<MonitorInfo> monitors)
    {
        var overlap = Overlap(window, monitor);
        return overlap > 0 && monitors.All(other => Overlap(window, other) <= overlap);
    }

    private static long Overlap(ScreenRect window, MonitorInfo monitor) =>
        ScreenGeometry.Area(ScreenGeometry.Intersect(window, monitor.Bounds));
}
