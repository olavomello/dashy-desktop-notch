using System.Runtime.InteropServices;

namespace Dashy.Desktop.Sounds;

/// <summary>The part of Core Audio that is needed, and the objects it takes.</summary>
internal static class MacInterop
{
    public const uint SystemObject = 1;
    public const uint NoObject = 0;

    /// <summary>What macOS says after a minute of waiting for the user to allow the app to listen.</summary>
    public const int TookTooLong = 0x10004003;

    private const string CoreAudio = "/System/Library/Frameworks/CoreAudio.framework/CoreAudio";
    private const string Foundation = "/System/Library/Frameworks/Foundation.framework/Foundation";
    private const string Objects = "/usr/lib/libobjc.A.dylib";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int SoundCallback(uint device, IntPtr now, IntPtr input, IntPtr inputTime, IntPtr output, IntPtr outputTime, IntPtr data);

    /// <summary>The default device to listen with. Zero when there is none.</summary>
    public static uint DefaultInput => TryRead(SystemObject, "dIn ", out uint device) ? device : NoObject;

    /// <summary>Samples per second. Zero when the device is gone.</summary>
    public static double RateOf(uint device) => TryRead(device, "nsrt", out double rate) ? rate : 0;

    /// <summary>Returns the object with everything the computer plays, still heard by the user as before.</summary>
    /// <param name="name">What a device asks for to hear it.</param>
    /// <exception cref="PlatformNotSupportedException">macOS is older than 14.2.</exception>
    public static uint ListenToAll(out string name)
    {
        NativeLibrary.Load(Foundation);
        NativeLibrary.Load(CoreAudio);
        if (ClassNamed("CATapDescription") is var kind && kind == IntPtr.Zero)
        {
            throw new PlatformNotSupportedException("It needs macOS 14.2.");
        }

        var pool = OpenPool();
        var description = IntPtr.Zero;
        try
        {
            description = Send(Send(kind, "alloc"), "initMonoGlobalTapButExcludeProcesses:", Send(ClassNamed("NSArray"), "array"));
            Send(description, "setPrivate:", true);
            name = TextOf(Send(Send(description, "UUID"), "UUIDString"));
            Check(CreateTap(description, out var tap), "listen to the computer");
            return tap;
        }
        finally
        {
            if (description != IntPtr.Zero)
            {
                Send(description, "release");
            }

            ClosePool(pool);
        }
    }

    /// <summary>A device that only this app sees, with nothing but what the computer plays.</summary>
    public static uint DeviceFor(string tap)
    {
        var pool = OpenPool();
        try
        {
            var heard = Dictionary();
            Put(heard, "uid", Text(tap));
            Put(heard, "drift", Yes());
            var description = Dictionary();
            Put(description, "name", Text("Dashy"));
            Put(description, "uid", Text($"io.github.olavomello.dashy.{Guid.NewGuid()}"));
            Put(description, "private", Yes());
            Put(description, "taps", Send(ClassNamed("NSArray"), "arrayWithObject:", heard));
            Check(CreateDevice(description, out var device), "make the device to listen with");
            return device;
        }
        finally
        {
            ClosePool(pool);
        }
    }

    /// <summary>Leaves a window out of pictures of the screen, for the apps that respect it.</summary>
    public static void SetPrivate(IntPtr window, bool isPrivate) => SendNumber(window, Selector("setSharingType:"), isPrivate ? 0 : 1);

    public static void Check(int status, string action)
    {
        if (status != 0)
        {
            throw new IOException($"Could not {action} ({status}).");
        }
    }

    [DllImport(CoreAudio, EntryPoint = "AudioHardwareDestroyProcessTap")]
    public static extern int DestroyTap(uint tap);

    [DllImport(CoreAudio, EntryPoint = "AudioHardwareDestroyAggregateDevice")]
    public static extern int DestroyDevice(uint device);

    [DllImport(CoreAudio, EntryPoint = "AudioDeviceCreateIOProcID")]
    public static extern int AddCallback(uint device, SoundCallback callback, IntPtr data, out IntPtr id);

    [DllImport(CoreAudio, EntryPoint = "AudioDeviceDestroyIOProcID")]
    public static extern int RemoveCallback(uint device, IntPtr id);

    [DllImport(CoreAudio, EntryPoint = "AudioDeviceStart")]
    public static extern int Start(uint device, IntPtr id);

    [DllImport(CoreAudio, EntryPoint = "AudioDeviceStop")]
    public static extern int Stop(uint device, IntPtr id);

    [DllImport(CoreAudio, EntryPoint = "AudioHardwareCreateProcessTap")]
    private static extern int CreateTap(IntPtr description, out uint tap);

    [DllImport(CoreAudio, EntryPoint = "AudioHardwareCreateAggregateDevice")]
    private static extern int CreateDevice(IntPtr description, out uint device);

    [DllImport(CoreAudio, EntryPoint = "AudioObjectGetPropertyData")]
    private static extern int Read(uint target, in Property property, uint extraSize, IntPtr extra, ref uint size, IntPtr data);

    [DllImport(Objects, EntryPoint = "objc_autoreleasePoolPush")]
    private static extern IntPtr OpenPool();

    [DllImport(Objects, EntryPoint = "objc_autoreleasePoolPop")]
    private static extern void ClosePool(IntPtr pool);

    [DllImport(Objects, EntryPoint = "objc_getClass")]
    private static extern IntPtr ClassNamed([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport(Objects, EntryPoint = "sel_registerName")]
    private static extern IntPtr Selector([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport(Objects, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendNothing(IntPtr target, IntPtr selector);

    [DllImport(Objects, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendOne(IntPtr target, IntPtr selector, IntPtr value);

    [DllImport(Objects, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendTwo(IntPtr target, IntPtr selector, IntPtr first, IntPtr second);

    [DllImport(Objects, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendFlag(IntPtr target, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool value);

    [DllImport(Objects, EntryPoint = "objc_msgSend")]
    private static extern void SendNumber(IntPtr target, IntPtr selector, nint value);

    [DllImport(Objects, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendText(IntPtr target, IntPtr selector, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);

    private static IntPtr Send(IntPtr target, string message) => SendNothing(target, Selector(message));

    private static IntPtr Send(IntPtr target, string message, IntPtr value) => SendOne(target, Selector(message), value);

    private static IntPtr Send(IntPtr target, string message, bool value) => SendFlag(target, Selector(message), value);

    private static IntPtr Text(string text) => SendText(ClassNamed("NSString"), Selector("stringWithUTF8String:"), text);

    private static string TextOf(IntPtr text) => Marshal.PtrToStringUTF8(Send(text, "UTF8String")) ?? "";

    private static IntPtr Yes() => Send(ClassNamed("NSNumber"), "numberWithBool:", true);

    private static IntPtr Dictionary() => Send(ClassNamed("NSMutableDictionary"), "dictionary");

    private static void Put(IntPtr dictionary, string key, IntPtr value) => SendTwo(dictionary, Selector("setObject:forKey:"), value, Text(key));

    private static bool TryRead<T>(uint target, string selector, out T value)
        where T : unmanaged
    {
        var property = new Property { Selector = Code(selector), Scope = Code("glob") };
        var size = (uint)Marshal.SizeOf<T>();
        var data = Marshal.AllocHGlobal((int)size);
        try
        {
            var isRead = Read(target, property, 0, IntPtr.Zero, ref size, data) == 0;
            value = isRead ? Marshal.PtrToStructure<T>(data) : default;
            return isRead;
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }

    /// <summary>These names are four letters in one number.</summary>
    private static uint Code(string letters) => letters.Aggregate(0u, (code, letter) => (code << 8) | letter);

    [StructLayout(LayoutKind.Sequential)]
    private struct Property
    {
        public uint Selector;
        public uint Scope;
        public uint Element;
    }
}
