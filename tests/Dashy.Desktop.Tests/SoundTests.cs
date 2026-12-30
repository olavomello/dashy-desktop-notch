using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Dashy.App.Captions;
using Dashy.Core.Captions;
using Dashy.Desktop.Sounds;
using Dashy.Speech;

namespace Dashy.Desktop.Tests;

public class SoundTests
{
    /// <summary>Set where there is something to play with, as in scripts/try-desktop.sh.</summary>
    private const string Switch = "DASHY_TRY_SOUND";
    private const double Pitch = 440;

    [Fact]
    public void Makes_one_channel_of_all_there_are()
    {
        var pieces = new float[][] { [1, 0, 0.5f, 0.5f], [0.5f, -0.5f] };
        var held = pieces.Select(p => GCHandle.Alloc(p, GCHandleType.Pinned)).ToArray();
        var list = Marshal.AllocHGlobal(8 + (pieces.Length * 16));
        try
        {
            Marshal.WriteInt64(list, pieces.Length);
            for (var i = 0; i < pieces.Length; i++)
            {
                Marshal.WriteInt32(list, 8 + (i * 16), i == 0 ? 2 : 1);
                Marshal.WriteInt32(list, 12 + (i * 16), pieces[i].Length * sizeof(float));
                Marshal.WriteIntPtr(list, 16 + (i * 16), held[i].AddrOfPinnedObject());
            }

            Assert.Equal([0.5f, 1f / 6], MacSound.Mix(list));
            Assert.Empty(MacSound.Mix(IntPtr.Zero));
        }
        finally
        {
            Marshal.FreeHGlobal(list);
            Array.ForEach(held, h => h.Free());
        }
    }

    /// <summary>As far as it goes on a Mac with nobody there to allow it.</summary>
    [Fact]
    public void Gets_ready_to_listen_on_a_Mac()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS() && Environment.GetEnvironmentVariable(Switch) is { Length: > 0 }, "Only on a Mac, when asked for.");
        var tap = MacInterop.ListenToAll(out var name);
        var device = MacInterop.DeviceFor(name);

        Assert.InRange(MacInterop.RateOf(device), 8000, 192000);

        Assert.Equal(0, MacInterop.DestroyDevice(device));
        Assert.Equal(0, MacInterop.DestroyTap(tap));
    }

    [Fact]
    public async Task Hears_what_the_computer_plays()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable(Switch) is { Length: > 0 }, "Only where there is sound.");
        var file = Path.Combine(Path.GetTempPath(), $"dashy-{Guid.NewGuid()}.wav");
        await File.WriteAllBytesAsync(file, Tone(seconds: 5), TestContext.Current.CancellationToken);
        using var source = SoundListener.ForThisSystem(hearsMicrophone: false, TimeProvider.System);
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        using var player = Process.Start(OperatingSystem.IsMacOS() ? "afplay" : "paplay", file);
        await Task.Delay(1500, TestContext.Current.CancellationToken);
        source.Take();
        await Task.Delay(2000, TestContext.Current.CancellationToken);

        var heard = source.Take();
        player.Kill();
        File.Delete(file);

        Assert.InRange(heard.Length, Sound.Samples(1.5), Sound.Samples(2.6));
        Assert.True(ShareOf(heard, Pitch) > 0.8, $"Heard {heard.Length} samples, the loudest {heard.Max()}, with {ShareOf(heard, Pitch):P0} of the tone.");
    }

    /// <summary>Downloads the voice model, so it runs only when asked for by hand.</summary>
    [Fact]
    public async Task Turns_what_the_computer_plays_into_text()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable(Switch) == "all", "Only when asked for.");
        var cancel = TestContext.Current.CancellationToken;
        var folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
        using var models = new SpeechModels(new HttpClientHandler(), folder);
        await models.DownloadAsync(SpeechModelKind.Fast, new Progress<double>(), cancel);
        using var reader = new WhisperReader(models.PathOf(SpeechModel.Of(SpeechModelKind.Fast)), models.PathOf(SpeechModel.Voice), "en");
        using var source = SoundListener.ForThisSystem(hearsMicrophone: false, TimeProvider.System);
        var writer = new CaptionWriter(source, reader, TimeProvider.System);
        using var speaker = Process.Start(OperatingSystem.IsMacOS() ? "say" : "espeak-ng", "\"Good morning. The meeting starts at ten.\"");
        var text = "";
        for (var end = Environment.TickCount64 + 20_000; Environment.TickCount64 < end && !text.Contains("meeting", StringComparison.OrdinalIgnoreCase);)
        {
            await Task.Delay(100, cancel);
            text = writer.Write(cancel) is var (said, saying) ? said + saying : text;
        }

        Assert.Contains("meeting", text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>How much of the sound is this tone, from 0 to 1.</summary>
    private static double ShareOf(float[] sound, double pitch)
    {
        double sine = 0, cosine = 0, all = 0;
        for (var i = 0; i < sound.Length; i++)
        {
            var angle = 2 * Math.PI * pitch * i / Sound.Rate;
            sine += sound[i] * Math.Sin(angle);
            cosine += sound[i] * Math.Cos(angle);
            all += sound[i] * sound[i];
        }

        return all < 1e-6 ? 0 : 2 * ((sine * sine) + (cosine * cosine)) / (sound.Length * all);
    }

    private static byte[] Tone(int seconds)
    {
        const int Rate = 48000;
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        var size = seconds * Rate * sizeof(short);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + size);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * sizeof(short));
        writer.Write((short)sizeof(short));
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(size);
        for (var i = 0; i < seconds * Rate; i++)
        {
            writer.Write((short)(12000 * Math.Sin(2 * Math.PI * Pitch * i / Rate)));
        }

        return file.ToArray();
    }
}
