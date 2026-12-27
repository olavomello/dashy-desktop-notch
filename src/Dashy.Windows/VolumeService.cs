using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Dashy.Core.Media;
using static Dashy.Windows.Audio.AudioInterop;

namespace Dashy.Windows;

/// <summary>Changes the volume of a player in the Windows mixer, or the one of the computer when the player is not there.</summary>
public sealed class VolumeService : IVolumeService
{
    private const int Active = 1;
    private const int LongestAppId = 256;

    private static readonly Guid NoContext = Guid.Empty;

    public VolumeState? Read(string source)
    {
        try
        {
            if (DefaultDevice() is not { } device)
            {
                return null;
            }

            if (FindPlayer(device, source) is [var player, ..])
            {
                return new(player.GetMasterVolume(), player.GetMute(), IsWholeComputer: false);
            }

            var computer = VolumeOf(device);
            return new(computer.GetMasterVolumeLevelScalar(), computer.GetMute(), IsWholeComputer: true);
        }
        catch (Exception e) when (IsDeviceGone(e))
        {
            return null;
        }
    }

    public void Change(string source, double level, bool isMuted)
    {
        var value = (float)Math.Clamp(level, 0, 1);
        try
        {
            if (DefaultDevice() is not { } device)
            {
                return;
            }

            var players = FindPlayer(device, source);
            foreach (var player in players)
            {
                player.SetMasterVolume(value, in NoContext);
                player.SetMute(isMuted, in NoContext);
            }

            if (players.Count == 0)
            {
                var computer = VolumeOf(device);
                computer.SetMasterVolumeLevelScalar(value, in NoContext);
                computer.SetMute(isMuted, in NoContext);
            }
        }
        catch (Exception e) when (IsDeviceGone(e))
        {
            // Headphones were unplugged or the player closed. The next reading shows what is there.
        }
    }

    private static bool IsDeviceGone(Exception e) => e is COMException or InvalidCastException or FileNotFoundException or UnauthorizedAccessException;

    private static IMMDevice? DefaultDevice() =>
        CreateEnumerator().GetDefaultAudioEndpoint(flow: 0, role: 1, out var device) == 0 ? device : null;

    private static IAudioEndpointVolume VolumeOf(IMMDevice device) =>
        (IAudioEndpointVolume)device.Activate(typeof(IAudioEndpointVolume).GUID, AllAccess, 0);

    /// <summary>The sounds of the player. When some are playing, the idle ones are left alone.</summary>
    private static List<ISimpleAudioVolume> FindPlayer(IMMDevice device, string source)
    {
        var sessions = ((IAudioSessionManager2)device.Activate(typeof(IAudioSessionManager2).GUID, AllAccess, 0)).GetSessionEnumerator();
        var found = new List<(ISimpleAudioVolume Volume, bool IsActive)>();
        for (var i = 0; i < sessions.GetCount(); i++)
        {
            var session = sessions.GetSession(i);
            var control = (IAudioSessionControl2)session;
            if (control.GetProcessId(out var process) >= 0 && process != 0 && IsPlayer(process, source))
            {
                found.Add(((ISimpleAudioVolume)session, control.GetState() == Active));
            }
        }

        var anyActive = found.Exists(f => f.IsActive);
        return [.. found.Where(f => f.IsActive || !anyActive).Select(f => f.Volume)];
    }

    private static bool IsPlayer(int processId, string source)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return PlayerMatch.IsSame(source, process.ProcessName, AppIdOf(process));
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false; // It closed, or it belongs to someone else.
        }
    }

    private static string? AppIdOf(Process process)
    {
        var length = LongestAppId;
        var id = new char[length];
        return GetApplicationUserModelId(process.SafeHandle, ref length, id) == 0 ? new string(id, 0, length - 1) : null;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetApplicationUserModelId(SafeHandle process, ref int length, [Out] char[] id);
}
