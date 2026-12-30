using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Dashy.Windows.Interop;

internal static class NativeMethods
{
    private const string User32 = "user32.dll";

    // Windows and messages

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    internal static extern nint GetModuleHandleW(string? moduleName);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    internal static extern uint GetCurrentThreadId();

    [DllImport(User32, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    internal static extern ushort RegisterClassExW(in WindowClass windowClass);

    [DllImport(User32, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnregisterClassW(string className, nint instance);

    [DllImport(User32, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    internal static extern nint CreateWindowExW(
        uint extendedStyle, string className, string? title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint parameter);

    [DllImport(User32, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyWindow(nint window);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern nint DefWindowProcW(nint window, uint message, nint wParam, nint lParam);

    [DllImport(User32, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PostMessageW(nint window, uint message, nint wParam, nint lParam);

    [DllImport(User32, ExactSpelling = true, SetLastError = true)]
    internal static extern nuint SetTimer(nint window, nuint id, uint milliseconds, nint procedure);

    [DllImport(User32, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool KillTimer(nint window, nuint id);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern nint SetThreadDpiAwarenessContext(nint context);

    // Shortcut

    [DllImport(User32, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint virtualKey);

    [DllImport(User32, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnregisterHotKey(nint window, int id);

    // Other apps' windows

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumWindows(EnumWindowsCallback callback, nint parameter);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindowVisible(nint window);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsIconic(nint window);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsZoomed(nint window);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern int GetWindowLongW(nint window, int index);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport(User32, CharSet = CharSet.Unicode, ExactSpelling = true)]
    internal static extern int GetWindowTextW(nint window, [Out] char[] text, int capacity);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern nint GetWindow(nint window, uint relation);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern nint GetForegroundWindow();

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetForegroundWindow(nint window);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern uint SendInput(uint count, MouseInput[] inputs, int size);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ShowWindow(nint window, int command);

    [DllImport(User32, CharSet = CharSet.Unicode, ExactSpelling = true)]
    internal static extern int GetClassNameW(nint window, [Out] char[] name, int capacity);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetWindowRect(nint window, out NativeRect bounds);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetLayeredWindowAttributes(
        nint window, out uint colorKey, out byte alpha, out uint flags);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern nint GetAncestor(nint window, uint kind);

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    internal static extern int DwmGetWindowAttribute(nint window, uint attribute, out int value, int size);

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    internal static extern int DwmGetWindowAttribute(nint window, uint attribute, out NativeRect value, int size);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern nint SetWinEventHook(
        uint firstEvent, uint lastEvent, nint module, WinEventCallback callback, uint process, uint thread, uint flags);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWinEvent(nint hook);

    // Picture of a window

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsHungAppWindow(nint window);

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PrintWindow(nint window, nint canvas, uint flags);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern nint GetDC(nint window);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern int ReleaseDC(nint window, nint canvas);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    internal static extern nint CreateCompatibleDC(nint canvas);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeleteDC(nint canvas);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    internal static extern nint CreateDIBSection(nint canvas, in BitmapHeader header, uint usage, out nint bits, nint section, uint offset);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    internal static extern nint SelectObject(nint canvas, nint item);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeleteObject(nint item);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GdiFlush();

    // Processes

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    internal static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint process);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool Process32FirstW(SafeFileHandle snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool Process32NextW(SafeFileHandle snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint process);

    // Monitors

    [DllImport(User32, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumDisplayMonitors(
        nint deviceContext, nint clip, EnumMonitorsCallback callback, nint parameter);

    [DllImport(User32, CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetMonitorInfoW(nint monitor, ref MonitorDetails details);

    [DllImport(User32, CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumDisplayDevicesW(
        string? device, uint index, ref DisplayDevice displayDevice, uint flags);

    [DllImport("shcore.dll", ExactSpelling = true)]
    internal static extern int GetDpiForMonitor(nint monitor, int kind, out uint dpiX, out uint dpiY);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern int QueryDisplayConfig(
        uint flags, ref uint pathCount, [Out] DisplayPath[] paths, ref uint modeCount, [Out] DisplayMode[] modes,
        nint topology);

    [DllImport(User32, ExactSpelling = true)]
    internal static extern int DisplayConfigGetDeviceInfo(ref DisplayTargetName name);
}
