using System.Runtime.InteropServices;
using Dashy.Core.Platform;
using Dashy.Windows.Interop;

namespace Dashy.Windows.AppWindows;

/// <summary>Reads the relevant windows of other apps. Nothing here waits for those apps to answer.</summary>
internal static class WindowReader
{
    private const int StyleIndex = -16;
    private const int ExtendedStyleIndex = -20;
    private const uint CaptionStyle = 0x00C00000;
    private const uint FrameBoundsAttribute = 9;
    private const uint CloakedAttribute = 14;
    private const uint AlphaFlag = 2;
    private const int MaxClassNameLength = 256;

    /// <summary>Highest window first.</summary>
    public static IReadOnlyList<TopLevelWindow> Read()
    {
        using var pixels = new PhysicalPixelScope();
        var windows = new List<TopLevelWindow>();
        var className = new char[MaxClassNameLength + 1];
        _ = NativeMethods.EnumWindows((handle, _) =>
        {
            if (NativeMethods.IsWindowVisible(handle) && ReadWindow(handle, className) is { } window)
            {
                windows.Add(window);
            }

            return true;
        }, 0);
        return windows;
    }

    /// <summary>A quick check for windows that just reported an event.</summary>
    public static bool MayBeRelevant(nint handle) =>
        NativeMethods.IsWindowVisible(handle)
        && WindowFilter.HasRelevantStyle((uint)NativeMethods.GetWindowLongW(handle, ExtendedStyleIndex));

    private static TopLevelWindow? ReadWindow(nint handle, char[] className)
    {
        var extendedStyle = (uint)NativeMethods.GetWindowLongW(handle, ExtendedStyleIndex);
        _ = NativeMethods.GetWindowThreadProcessId(handle, out var processId);
        var traits = new WindowTraits(
            new string(className, 0, NativeMethods.GetClassNameW(handle, className, className.Length)),
            extendedStyle,
            IsVisible: true,
            NativeMethods.IsIconic(handle),
            IsCloaked(handle),
            processId == Environment.ProcessId,
            ReadAlpha(handle, extendedStyle));
        if (!WindowFilter.IsRelevant(traits) || ReadBounds(handle) is not { } bounds)
        {
            return null;
        }

        var style = (uint)NativeMethods.GetWindowLongW(handle, StyleIndex);
        return new TopLevelWindow(
            handle,
            bounds,
            NativeMethods.IsZoomed(handle),
            (style & CaptionStyle) == CaptionStyle,
            (extendedStyle & WindowFilter.LayeredStyle) == 0);
    }

    private static bool IsCloaked(nint handle) =>
        NativeMethods.DwmGetWindowAttribute(handle, CloakedAttribute, out int cloaked, sizeof(int)) == 0
        && cloaked != 0;

    private static byte? ReadAlpha(nint handle, uint extendedStyle) =>
        (extendedStyle & WindowFilter.LayeredStyle) != 0
        && NativeMethods.GetLayeredWindowAttributes(handle, out _, out var alpha, out var flags)
        && (flags & AlphaFlag) != 0
            ? alpha
            : null;

    private static ScreenRect? ReadBounds(nint handle)
    {
        var hasFrame = NativeMethods.DwmGetWindowAttribute(
            handle, FrameBoundsAttribute, out NativeRect bounds, Marshal.SizeOf<NativeRect>()) == 0;
        return hasFrame || NativeMethods.GetWindowRect(handle, out bounds) ? bounds.ToScreenRect() : null;
    }
}
