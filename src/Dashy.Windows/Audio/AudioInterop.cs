using System.Runtime.InteropServices;

namespace Dashy.Windows.Audio;

/// <summary>The parts of the Windows Core Audio API used here. Members that are not used only keep their place.</summary>
internal static class AudioInterop
{
    public const int AllAccess = 23; // CLSCTX_ALL

    public static IMMDeviceEnumerator CreateEnumerator() =>
        (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), throwOnError: true)!)!;

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints();

        [PreserveSig]
        int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice? device);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDevice
    {
        [return: MarshalAs(UnmanagedType.IUnknown)]
        object Activate(in Guid id, int context, nint parameters);
    }

    [ComImport]
    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionManager2
    {
        void GetAudioSessionControl();

        void GetSimpleAudioVolume();

        IAudioSessionEnumerator GetSessionEnumerator();
    }

    [ComImport]
    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionEnumerator
    {
        int GetCount();

        [return: MarshalAs(UnmanagedType.IUnknown)]
        object GetSession(int index);
    }

    [ComImport]
    [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionControl2
    {
        int GetState();

        void GetDisplayName();

        void SetDisplayName();

        void GetIconPath();

        void SetIconPath();

        void GetGroupingParam();

        void SetGroupingParam();

        void RegisterAudioSessionNotification();

        void UnregisterAudioSessionNotification();

        void GetSessionIdentifier();

        void GetSessionInstanceIdentifier();

        /// <summary>Also answers with a success code of its own when the session belongs to many processes.</summary>
        [PreserveSig]
        int GetProcessId(out int process);
    }

    [ComImport]
    [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ISimpleAudioVolume
    {
        void SetMasterVolume(float level, in Guid context);

        float GetMasterVolume();

        void SetMute([MarshalAs(UnmanagedType.Bool)] bool isMuted, in Guid context);

        [return: MarshalAs(UnmanagedType.Bool)]
        bool GetMute();
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify();

        void UnregisterControlChangeNotify();

        void GetChannelCount();

        void SetMasterVolumeLevel();

        void SetMasterVolumeLevelScalar(float level, in Guid context);

        void GetMasterVolumeLevel();

        float GetMasterVolumeLevelScalar();

        void SetChannelVolumeLevel();

        void SetChannelVolumeLevelScalar();

        void GetChannelVolumeLevel();

        void GetChannelVolumeLevelScalar();

        void SetMute([MarshalAs(UnmanagedType.Bool)] bool isMuted, in Guid context);

        [return: MarshalAs(UnmanagedType.Bool)]
        bool GetMute();
    }
}
