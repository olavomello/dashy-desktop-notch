using System.Runtime.InteropServices;
using Dashy.Core.Captions;
using static Dashy.Windows.Audio.AudioInterop;

namespace Dashy.Windows.Audio;

/// <summary>Hears what the computer plays or what the microphone gets, through the devices chosen in Windows.</summary>
public sealed class SoundCapture : ISoundSource
{
    private const int Shared = 0;

    /// <summary>AUDCLNT_STREAMFLAGS AUTOCONVERTPCM and SRC_DEFAULT_QUALITY: Windows changes the format.</summary>
    private const uint Convert = 0x8800_0000;
    private const uint Loopback = 0x0002_0000;
    private const int Silent = 2;
    private const long BufferTime = 10_000_000; // One second, in units of 100 ns.
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan DeviceCheck = TimeSpan.FromSeconds(2);

    private readonly bool _isMicrophone;
    private readonly SteadySound _sound;
    private readonly ManualResetEventSlim _closing = new();
    private readonly Thread _thread;
    private volatile Exception? _problem;

    private SoundCapture(bool isMicrophone, TimeProvider time)
    {
        _isMicrophone = isMicrophone;
        _sound = new SteadySound(time);
        _thread = new Thread(Run) { IsBackground = true, Name = "Sound" };
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
    }

    /// <summary>What the computer plays, such as the others in a meeting.</summary>
    public static SoundCapture OfComputer(TimeProvider time) => new(isMicrophone: false, time);

    public static SoundCapture OfMicrophone(TimeProvider time) => new(isMicrophone: true, time);

    public float[] Take() => _problem is { } problem
        ? throw new IOException(_isMicrophone ? "The microphone cannot be heard." : "The computer cannot be heard.", problem)
        : _sound.Take();

    public void Dispose()
    {
        _closing.Set();
        _thread.Join();
        _closing.Dispose();
    }

    private void Run()
    {
        try
        {
            while (!_closing.IsSet)
            {
                Hear();
            }
        }
        catch (Exception e)
        {
            _problem = e; // Told to whoever takes the sound.
        }
    }

    /// <summary>Until another device is chosen, or this one is gone.</summary>
    private void Hear()
    {
        var devices = CreateEnumerator();
        if (DefaultDevice(devices) is not { } device)
        {
            // Nothing to hear with yet, such as a headset being connected.
            _closing.Wait(DeviceCheck);
            return;
        }

        var name = device.GetId();
        var client = (IAudioClient)device.Activate(typeof(IAudioClient).GUID, AllAccess, 0);
        try
        {
            var format = WaveFormat.Speech;
            client.Initialize(Shared, Convert | (_isMicrophone ? 0 : Loopback), BufferTime, 0, in format, 0);
            var capture = (IAudioCaptureClient)client.GetService(typeof(IAudioCaptureClient).GUID);
            client.Start();
            var next = Environment.TickCount64 + (long)DeviceCheck.TotalMilliseconds;
            while (!_closing.Wait(Interval))
            {
                Drain(capture);
                if (Environment.TickCount64 >= next)
                {
                    next += (long)DeviceCheck.TotalMilliseconds;
                    if (DefaultDevice(devices)?.GetId() != name)
                    {
                        break;
                    }
                }
            }

            client.Stop();
        }
        catch (COMException e) when (e.HResult is DeviceGone or ServiceGone)
        {
            _closing.Wait(Interval);
        }
        finally
        {
            Marshal.FinalReleaseComObject(client);
        }
    }

    private IMMDevice? DefaultDevice(IMMDeviceEnumerator devices)
    {
        const int Multimedia = 1;
        return devices.GetDefaultAudioEndpoint(_isMicrophone ? 1 : 0, Multimedia, out var device) >= 0 ? device : null;
    }

    private unsafe void Drain(IAudioCaptureClient capture)
    {
        while (capture.GetNextPacketSize() > 0)
        {
            capture.GetBuffer(out var data, out var frames, out var flags, out _, out _);
            if ((flags & Silent) != 0)
            {
                _sound.Add(new float[frames]);
            }
            else
            {
                _sound.Add(new ReadOnlySpan<float>((void*)data, (int)frames));
            }

            capture.ReleaseBuffer(frames);
        }
    }
}
