using System.ComponentModel;
using System.Diagnostics;
using Dashy.App.Hosting;

namespace Dashy.Desktop.Integration;

/// <summary>The soft bell of a finished timer, played by a program that comes with the system.</summary>
internal sealed class DoneSound(ErrorLog log)
{
    private static readonly string File = Path.Combine(AppContext.BaseDirectory, "TimerDone.wav");

    /// <summary>The first that exists plays it. Without any, the notch still shows that the time is up.</summary>
    private static string[] Players => OperatingSystem.IsMacOS() ? ["/usr/bin/afplay"]
        : OperatingSystem.IsLinux() ? ["pw-play", "paplay", "aplay"]
        : [];

    public void Play()
    {
        foreach (var player in Players)
        {
            try
            {
                Process.Start(new ProcessStartInfo(player, [File]) { UseShellExecute = false })?.Dispose();
                return;
            }
            catch (Exception e) when (e is Win32Exception or InvalidOperationException)
            {
                log.Write("play sound", e);
            }
        }
    }
}
