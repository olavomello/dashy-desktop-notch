using Avalonia;
using Avalonia.Controls;
using Dashy.Core.Platform;

namespace Dashy.Desktop.Shell;

internal static class Monitors
{
    public static IReadOnlyList<MonitorInfo> Of(Window window) =>
        [.. window.Screens.All.Select((screen, index) =>
        {
            var name = string.IsNullOrWhiteSpace(screen.DisplayName) ? $"{Texts.Monitor} {index + 1}" : screen.DisplayName;

            // Two equal monitors have the same name, so where they are tells them apart.
            return new MonitorInfo($"{name} {screen.Bounds.X},{screen.Bounds.Y}", name, screen.IsPrimary, RectOf(screen.Bounds), RectOf(screen.WorkingArea), screen.Scaling);
        })];

    private static ScreenRect RectOf(PixelRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);
}
