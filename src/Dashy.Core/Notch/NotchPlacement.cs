using Dashy.Core.Platform;

namespace Dashy.Core.Notch;

public static class NotchPlacement
{
    /// <summary>The chosen monitor, or the primary one when it is gone. Null only when there is no monitor.</summary>
    public static MonitorInfo? ChooseMonitor(IReadOnlyList<MonitorInfo> monitors, string? preferredId) =>
        monitors.FirstOrDefault(m => m.Id == preferredId)
        ?? monitors.FirstOrDefault(m => m.IsPrimary)
        ?? monitors.FirstOrDefault();

    /// <summary>Places the notch on the top edge, always fully inside the monitor.</summary>
    /// <param name="position">Center of the notch along the edge, from 0 (left) to 1 (right).</param>
    public static ScreenRect Place(ScreenRect monitor, int width, int height, double position)
    {
        var left = monitor.X + (int)Math.Round(monitor.Width * position - width / 2.0);
        var rightmost = monitor.X + Math.Max(0, monitor.Width - width);
        return new ScreenRect(Math.Clamp(left, monitor.X, rightmost), monitor.Y, width, height);
    }
}
