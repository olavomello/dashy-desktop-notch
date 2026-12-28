using System.Runtime.InteropServices;
using Dashy.Core.Platform;
using Dashy.Windows.AppWindows;
using Dashy.Windows.Interop;

namespace Dashy.Windows;

/// <summary>What one window of another app looks like. Taken only when the user asks.</summary>
/// <param name="Pixels">Rows from the top, four bytes each pixel: blue, green, red and nothing.</param>
public sealed record WindowPicture(string Title, int Width, int Height, byte[] Pixels)
{
    private const uint WholeContent = 2;
    private const uint TopmostStyle = 8;
    private const int ExtendedStyleIndex = -20;
    private const int LongestTitle = 512;
    private const int LargestSide = 16_384;
    private const int BytesPerPixel = 4;

    /// <summary>The window in front, not counting those of this program. Null when there is none, or it cannot be read.</summary>
    public static WindowPicture? TakeFront()
    {
        using var pixels = new PhysicalPixelScope();
        return FindFront() is { } window ? Take(window.Handle, window.Bounds) : null;
    }

    /// <param name="visible">Where the window is seen, without its invisible borders.</param>
    internal static WindowPicture? Take(nint window, ScreenRect visible)
    {
        using var pixels = new PhysicalPixelScope();
        if (NativeMethods.IsHungAppWindow(window) || !NativeMethods.GetWindowRect(window, out var outer))
        {
            return null;
        }

        var all = outer.ToScreenRect();
        if (all.Width is <= 0 or > LargestSide || all.Height is <= 0 or > LargestSide || Draw(window, all.Width, all.Height) is not { } drawn)
        {
            return null;
        }

        // The drawing includes the invisible borders around the window.
        var (left, top) = (Math.Clamp(visible.X - all.X, 0, all.Width - 1), Math.Clamp(visible.Y - all.Y, 0, all.Height - 1));
        var (width, height) = (Math.Min(visible.Width, all.Width - left), Math.Min(visible.Height, all.Height - top));
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        var kept = new byte[width * height * BytesPerPixel];
        for (var row = 0; row < height; row++)
        {
            drawn.AsSpan((((top + row) * all.Width) + left) * BytesPerPixel, width * BytesPerPixel).CopyTo(kept.AsSpan(row * width * BytesPerPixel));
        }

        var title = new char[LongestTitle];
        return new(new string(title, 0, NativeMethods.GetWindowTextW(window, title, title.Length)), width, height, kept);
    }

    /// <summary>While the user types in Dashy, no other window is active. Then small ones pinned on top do not count.</summary>
    private static TopLevelWindow? FindFront()
    {
        var windows = WindowReader.Read();
        var active = NativeMethods.GetForegroundWindow();
        return windows.FirstOrDefault(w => w.Handle == active)
            ?? windows.FirstOrDefault(w => ((uint)NativeMethods.GetWindowLongW(w.Handle, ExtendedStyleIndex) & TopmostStyle) == 0)
            ?? windows.FirstOrDefault();
    }

    private static byte[]? Draw(nint window, int width, int height)
    {
        var screen = NativeMethods.GetDC(0);
        var canvas = NativeMethods.CreateCompatibleDC(screen);
        var header = new BitmapHeader { Size = (uint)Marshal.SizeOf<BitmapHeader>(), Width = width, Height = -height, Planes = 1, BitCount = BytesPerPixel * 8 };
        var bitmap = NativeMethods.CreateDIBSection(canvas, in header, 0, out var bits, 0, 0);
        try
        {
            if (bitmap == 0)
            {
                return null;
            }

            var before = NativeMethods.SelectObject(canvas, bitmap);
            var isDrawn = NativeMethods.PrintWindow(window, canvas, WholeContent);
            _ = NativeMethods.GdiFlush();
            _ = NativeMethods.SelectObject(canvas, before);
            if (!isDrawn)
            {
                return null;
            }

            var pixels = new byte[width * height * BytesPerPixel];
            Marshal.Copy(bits, pixels, 0, pixels.Length);
            return pixels;
        }
        finally
        {
            _ = NativeMethods.DeleteObject(bitmap);
            _ = NativeMethods.DeleteDC(canvas);
            _ = NativeMethods.ReleaseDC(0, screen);
        }
    }
}
