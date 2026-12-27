using Dashy.Core.Platform;
using Dashy.Windows.AppWindows;

namespace Dashy.Windows.Tests;

internal static class Samples
{
    public static readonly ScreenRect FullArea = new(0, 0, 1920, 1080);
    public static readonly ScreenRect WorkArea = new(0, 0, 1920, 1032);

    public static readonly MonitorInfo Left = new("left", "Left", true, FullArea, WorkArea, 1);

    /// <summary>No taskbar here, so the work area is the whole monitor.</summary>
    public static readonly MonitorInfo Right = new(
        "right", "Right", false, new(1920, 0, 2560, 1440), new(1920, 0, 2560, 1440), 1.5);

    public static TopLevelWindow Window(
        ScreenRect bounds, bool maximized = false, bool caption = true, bool hides = true) =>
        new(1, bounds, maximized, caption, hides);
}

internal sealed class FakeMonitorService : IMonitorService
{
    public event EventHandler? Changed;

    public IReadOnlyList<MonitorInfo> Monitors { get; set; } = [Samples.Left];

    public bool HasSubscribers => Changed is not null;

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
