using System.Runtime.InteropServices;
using Dashy.Core.Platform;

namespace Dashy.Windows.Interop;

internal delegate nint WindowProcedure(nint window, uint message, nint wParam, nint lParam);

[return: MarshalAs(UnmanagedType.Bool)]
internal delegate bool EnumWindowsCallback(nint window, nint parameter);

[return: MarshalAs(UnmanagedType.Bool)]
internal delegate bool EnumMonitorsCallback(nint monitor, nint deviceContext, nint clip, nint parameter);

internal delegate void WinEventCallback(
    nint hook, uint eventType, nint window, int objectId, int childId, uint thread, uint time);

[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;

    public readonly ScreenRect ToScreenRect() => new(Left, Top, Right - Left, Bottom - Top);
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct WindowClass
{
    public uint Size;
    public uint Style;
    public nint Procedure;
    public int ClassExtra;
    public int WindowExtra;
    public nint Instance;
    public nint Icon;
    public nint Cursor;
    public nint Background;
    public string? MenuName;
    public string ClassName;
    public nint SmallIcon;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct MonitorDetails
{
    public int Size;
    public NativeRect Bounds;
    public NativeRect WorkArea;
    public uint Flags;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
    public string DeviceName;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct DisplayDevice
{
    public int Size;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
    public string DeviceName;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string Description;

    public uint StateFlags;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string DeviceId;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string DeviceKey;
}

/// <summary>DISPLAYCONFIG_PATH_INFO. Only the target identity is read; the rest keeps the native size.</summary>
[StructLayout(LayoutKind.Explicit, Size = 72, Pack = 4)]
internal struct DisplayPath
{
    [FieldOffset(20)]
    public ulong TargetAdapter;

    [FieldOffset(28)]
    public uint TargetId;
}

/// <summary>DISPLAYCONFIG_MODE_INFO. Required by the call that lists the paths, never read.</summary>
[StructLayout(LayoutKind.Explicit, Size = 64, Pack = 4)]
internal struct DisplayMode
{
}

/// <summary>DISPLAYCONFIG_TARGET_DEVICE_NAME.</summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
internal struct DisplayTargetName
{
    public uint Type;
    public int Size;
    public ulong Adapter;
    public uint Id;
    public uint Flags;
    public uint OutputTechnology;
    public ushort ManufacturerId;
    public ushort ProductCode;
    public uint ConnectorInstance;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
    public string FriendlyName;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string DevicePath;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct ProcessEntry
{
    public uint Size;
    public uint Usage;
    public uint Id;
    public nuint DefaultHeap;
    public uint Module;
    public uint Threads;
    public uint Parent;
    public int Priority;
    public uint Flags;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
    public string Name;
}

/// <summary>Describes the pixels of a picture. A negative height puts the first row at the top.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BitmapHeader
{
    public uint Size;
    public int Width;
    public int Height;
    public ushort Planes;
    public ushort BitCount;
    public uint Compression;
    public uint SizeImage;
    public int XPelsPerMeter;
    public int YPelsPerMeter;
    public uint ClrUsed;
    public uint ClrImportant;
}

/// <summary>What Windows calls INPUT, for the mouse, which is the largest of its shapes.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MouseInput
{
    public uint Type;
    public MouseMovement Movement;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MouseMovement
{
    public int X;
    public int Y;
    public uint Data;
    public uint Flags;
    public uint Time;
    public nuint Extra;
}
