using System.ComponentModel;
using System.Runtime.InteropServices;
using Dashy.Core.Platform;

namespace Dashy.App.Shell;

internal static class NativeWindow
{
    private const int ExtendedStyle = -20;
    private const long ToolWindow = 0x80;
    private const long NoActivate = 0x08000000;
    private const uint OutOfCapture = 0x11;
    private const uint KeepZOrder = 0x0004;
    private const uint DoNotActivate = 0x0010;

    /// <summary>Stops the window from ever taking focus and hides it from Alt+Tab.</summary>
    public static void MakePassive(IntPtr window) =>
        SetWindowLongPtr(window, ExtendedStyle, GetWindowLongPtr(window, ExtendedStyle) | (nint)(ToolWindow | NoActivate));

    /// <summary>Lets the window take focus while the user types in it.</summary>
    public static void SetFocusable(IntPtr window, bool isFocusable)
    {
        var style = GetWindowLongPtr(window, ExtendedStyle);
        SetWindowLongPtr(window, ExtendedStyle, isFocusable ? style & ~(nint)NoActivate : style | (nint)NoActivate);
    }

    /// <summary>Leaves the window out of shared screens and recordings, or puts it back.</summary>
    public static void SetPrivate(IntPtr window, bool isPrivate) => SetWindowDisplayAffinity(window, isPrivate ? OutOfCapture : 0);

    /// <summary>Moves the window using physical pixels, which stay exact across monitors with different scaling.</summary>
    public static void Move(IntPtr window, ScreenRect target)
    {
        if (!SetWindowPos(window, 0, target.X, target.Y, target.Width, target.Height, KeepZOrder | DoNotActivate))
        {
            throw new Win32Exception();
        }
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(IntPtr window, int index, nint value);

    /// <summary>Horizontal position of the pointer on the desktop, in physical pixels.</summary>
    public static int PointerX() => GetCursorPos(out var point) ? point.X : throw new Win32Exception();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out NativePoint point);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }
}
