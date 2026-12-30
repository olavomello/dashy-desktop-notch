using System.Diagnostics;
using Dashy.Desktop.Sounds;
using static Dashy.Desktop.Sounds.MacInterop;

namespace Dashy.Desktop.Tests;

public class TempMac
{
    [Fact]
    public async Task Times_each_step()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS() && Environment.GetEnvironmentVariable("DASHY_TRY_SOUND") == "all", "Mac only.");
        var log = Environment.GetEnvironmentVariable("DASHY_PICTURES")! + "/steps.txt";
        var clock = Stopwatch.StartNew();
        void Note(string text) => File.AppendAllText(log, $"{clock.ElapsedMilliseconds} {text}\n");
        var work = Task.Run(() =>
        {
            try
            {
                var tap = ListenToAll(out var name);
                Note($"tap {tap} {name}");
                var device = DeviceFor(name);
                Note($"device {device} rate {RateOf(device)} input {DefaultInput}");
                var (count, most, samples) = (0, 0f, 0);
                SoundCallback callback = (_, _, input, _, _, _, _) =>
                {
                    var sound = MacSound.Mix(input);
                    count++;
                    samples += sound.Length;
                    most = Math.Max(most, sound.Length == 0 ? 0 : sound.Max());
                    return 0;
                };
                Note($"add {AddCallback(device, callback, IntPtr.Zero, out var id)}");
                using var player = Process.Start("afplay", "/System/Library/Sounds/Submarine.aiff");
                Note($"start {MacInterop.Start(device, id)}");
                Thread.Sleep(3000);
                Note($"heard {count} times, {samples} samples, loudest {most}");
                Note($"stop {Stop(device, id)} remove {RemoveCallback(device, id)}");
                Note($"end {DestroyDevice(device)} {DestroyTap(tap)}");
                GC.KeepAlive(callback);
            }
            catch (Exception e)
            {
                Note(e.ToString());
            }
        }, TestContext.Current.CancellationToken);
        for (var i = 0; i < 3 && !work.IsCompleted; i++)
        {
            await Task.Delay(8000, TestContext.Current.CancellationToken);
            using var picture = Process.Start("screencapture", $"-x {Environment.GetEnvironmentVariable("DASHY_PICTURES")}/ask-{i}.png");
            await picture.WaitForExitAsync(TestContext.Current.CancellationToken);
        }

        await work;
    }
}
