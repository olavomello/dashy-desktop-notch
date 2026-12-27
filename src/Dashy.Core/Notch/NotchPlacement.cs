using Dashy.Core.Platform;
using Dashy.Core.Settings;

namespace Dashy.Core.Notch;

public static class NotchPlacement
{
    private const double CenterPull = 12;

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

    /// <summary>
    /// Left of the notch inside its window. The window has the size of the open notch, so near a corner
    /// a smaller notch has to leave its middle to reach the same place.
    /// </summary>
    /// <param name="edge">Length of the top edge of the monitor.</param>
    /// <param name="window">Width of the window.</param>
    /// <param name="width">Width of the notch now.</param>
    /// <param name="position">Center of the notch along the edge, from 0 to 1.</param>
    public static double OffsetInWindow(double edge, double window, double width, double position) =>
        LeftOf(edge, width, position) - LeftOf(edge, window, position);

    /// <summary>Where the center really is, since the notch never leaves the monitor.</summary>
    public static double VisibleCenter(double edge, double width, double position)
    {
        var half = Math.Min(0.5, width / 2 / edge);
        return Math.Clamp(position, half, 1 - half);
    }

    /// <summary>New position after a drag. Close to the middle it settles exactly there.</summary>
    /// <param name="distance">How far the pointer moved, in the same unit as <paramref name="edge"/>.</param>
    /// <param name="start">Visible center when the drag started.</param>
    public static double Drag(double edge, double width, double start, double distance)
    {
        var position = VisibleCenter(edge, width, start + (distance / edge));
        return Math.Abs(position - AppSettings.CenterPosition) * edge < CenterPull ? AppSettings.CenterPosition : position;
    }

    private static double LeftOf(double edge, double width, double position) =>
        Math.Clamp((edge * position) - (width / 2), 0, Math.Max(0, edge - width));
}
