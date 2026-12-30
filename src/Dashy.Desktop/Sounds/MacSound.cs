using System.Runtime.InteropServices;
using Dashy.Core.Captions;
using static Dashy.Desktop.Sounds.MacInterop;

namespace Dashy.Desktop.Sounds;

/// <summary>
/// Hears what a Mac plays or what its microphone gets. macOS asks the user the first time, and sends silence
/// until they agree. It does not tell apps about a refusal.
/// </summary>
internal sealed class MacSound : SoundListener
{
    /// <summary>Of a list of buffers: how many there are, and then each one with its channels, size and place.</summary>
    private const int ListStart = 8;
    private const int BufferSize = 16;

    private readonly bool _isMicrophone;

    public MacSound(bool isMicrophone, TimeProvider time)
        : base(time)
    {
        _isMicrophone = isMicrophone;
        Start();
    }

    /// <summary>Makes one channel of all there are.</summary>
    internal static float[] Mix(IntPtr buffers)
    {
        var count = buffers == IntPtr.Zero ? 0 : Marshal.ReadInt32(buffers);
        float[] mixed = [];
        var total = 0;
        for (var i = 0; i < count; i++)
        {
            var buffer = buffers + ListStart + (i * BufferSize);
            var (channels, bytes, data) = (Marshal.ReadInt32(buffer), Marshal.ReadInt32(buffer, 4), Marshal.ReadIntPtr(buffer, 8));
            if (channels <= 0 || bytes <= 0 || data == IntPtr.Zero)
            {
                continue;
            }

            var sound = new float[bytes / sizeof(float)];
            Marshal.Copy(data, sound, 0, sound.Length);
            var frames = sound.Length / channels;
            if (mixed.Length < frames)
            {
                Array.Resize(ref mixed, frames);
            }

            for (var j = 0; j < frames * channels; j++)
            {
                mixed[j / channels] += sound[j];
            }

            total += channels;
        }

        return total > 1 ? Array.ConvertAll(mixed, sample => sample / total) : mixed;
    }

    protected override void Hear()
    {
        if (_isMicrophone)
        {
            if (DefaultInput is var microphone && microphone != NoObject)
            {
                Follow(microphone, () => DefaultInput == microphone);
            }
            else
            {
                Wait(DeviceCheck);
            }

            return;
        }

        var tap = ListenToAll(out var name);
        try
        {
            var device = DeviceFor(name);
            try
            {
                Follow(device, () => true);
            }
            finally
            {
                _ = DestroyDevice(device);
            }
        }
        finally
        {
            _ = DestroyTap(tap);
        }
    }

    /// <summary>Until the device changes, or is not the chosen one anymore.</summary>
    private void Follow(uint device, Func<bool> isChosen)
    {
        var rate = RateOf(device);
        if (rate <= 0)
        {
            // It was just disconnected.
            Wait(DeviceCheck);
            return;
        }

        var toSpeech = new SoundRate((int)Math.Round(rate));
        SoundCallback callback = (_, _, input, _, _, _, _) =>
        {
            Add(toSpeech.Convert(Mix(input)));
            return 0;
        };
        Check(AddCallback(device, callback, IntPtr.Zero, out var id), "listen");
        try
        {
            int started;
            while ((started = MacInterop.Start(device, id)) == TookTooLong && Wait(DeviceCheck))
            {
                // macOS is still waiting for the user to allow it.
            }

            Check(started, "start to listen");
            while (Wait(DeviceCheck) && isChosen() && RateOf(device) == rate)
            {
            }

            _ = Stop(device, id);
        }
        finally
        {
            _ = RemoveCallback(device, id);
            GC.KeepAlive(callback);
        }
    }
}
