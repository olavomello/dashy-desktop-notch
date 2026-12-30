using System.Runtime.InteropServices;

namespace Dashy.Desktop.Sounds;

/// <summary>The part of PulseAudio that is needed. PipeWire answers to it too.</summary>
internal static class PulseInterop
{
    public const int ContextReady = 4;
    public const int StreamReady = 2;
    public const int NoSuchDevice = 5;

    /// <summary>PA_STREAM_ADJUST_LATENCY: sound comes in pieces of the size asked for.</summary>
    public const int SmallPieces = 0x2000;

    private const string Library = "libpulse.so.0";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void ServerInfoCallback(IntPtr context, IntPtr info, IntPtr data);

    [DllImport(Library, EntryPoint = "pa_mainloop_new")]
    public static extern IntPtr NewLoop();

    [DllImport(Library, EntryPoint = "pa_mainloop_free")]
    public static extern void FreeLoop(IntPtr loop);

    [DllImport(Library, EntryPoint = "pa_mainloop_get_api")]
    public static extern IntPtr ApiOf(IntPtr loop);

    /// <summary>Returns how many events were handled, or less than zero when it failed.</summary>
    [DllImport(Library, EntryPoint = "pa_mainloop_iterate")]
    public static extern int Turn(IntPtr loop, int waits, IntPtr result);

    [DllImport(Library, EntryPoint = "pa_context_new")]
    public static extern IntPtr NewContext(IntPtr api, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport(Library, EntryPoint = "pa_context_connect")]
    public static extern int Connect(IntPtr context, IntPtr server, int flags, IntPtr spawning);

    [DllImport(Library, EntryPoint = "pa_context_disconnect")]
    public static extern void Disconnect(IntPtr context);

    [DllImport(Library, EntryPoint = "pa_context_unref")]
    public static extern void FreeContext(IntPtr context);

    [DllImport(Library, EntryPoint = "pa_context_get_state")]
    public static extern int StateOfContext(IntPtr context);

    [DllImport(Library, EntryPoint = "pa_context_errno")]
    public static extern int ErrorOf(IntPtr context);

    [DllImport(Library, EntryPoint = "pa_context_get_server_info")]
    public static extern IntPtr AskServer(IntPtr context, ServerInfoCallback callback, IntPtr data);

    [DllImport(Library, EntryPoint = "pa_operation_unref")]
    public static extern void FreeOperation(IntPtr operation);

    [DllImport(Library, EntryPoint = "pa_stream_new")]
    public static extern IntPtr NewStream(IntPtr context, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, in Format format, IntPtr channels);

    [DllImport(Library, EntryPoint = "pa_stream_connect_record")]
    public static extern int Record(IntPtr stream, [MarshalAs(UnmanagedType.LPUTF8Str)] string device, in Buffering buffering, int flags);

    [DllImport(Library, EntryPoint = "pa_stream_disconnect")]
    public static extern int StopRecording(IntPtr stream);

    [DllImport(Library, EntryPoint = "pa_stream_unref")]
    public static extern void FreeStream(IntPtr stream);

    [DllImport(Library, EntryPoint = "pa_stream_get_state")]
    public static extern int StateOfStream(IntPtr stream);

    [DllImport(Library, EntryPoint = "pa_stream_readable_size")]
    public static extern nuint Waiting(IntPtr stream);

    /// <summary>No data with a size is a gap.</summary>
    [DllImport(Library, EntryPoint = "pa_stream_peek")]
    public static extern int Peek(IntPtr stream, out IntPtr data, out nuint size);

    [DllImport(Library, EntryPoint = "pa_stream_drop")]
    public static extern int Drop(IntPtr stream);

    /// <summary>pa_sample_spec.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Format
    {
        public int Kind;
        public uint Rate;
        public byte Channels;
    }

    /// <summary>pa_buffer_attr, in bytes.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Buffering
    {
        public uint Longest;
        public uint Target;
        public uint Before;
        public uint Smallest;
        public uint Piece;
    }

    /// <summary>The start of pa_server_info.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ServerInfo
    {
        public IntPtr User;
        public IntPtr Host;
        public IntPtr Version;
        public IntPtr Name;
        public Format Format;
        public IntPtr DefaultSink;
        public IntPtr DefaultSource;
    }
}
