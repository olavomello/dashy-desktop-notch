using System.Runtime.InteropServices;
using Dashy.Core.Captions;
using static Dashy.Desktop.Sounds.PulseInterop;

namespace Dashy.Desktop.Sounds;

/// <summary>Hears what a Linux computer plays or what its microphone gets, through PulseAudio or PipeWire.</summary>
internal sealed class PulseSound : SoundListener
{
    private const int Float32 = 5;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly bool _isMicrophone;

    /// <summary>Kept here, or it would be collected while the library still holds it.</summary>
    private readonly ServerInfoCallback _onServer;
    private string? _device;
    private bool _hasHeard;

    public PulseSound(bool isMicrophone, TimeProvider time)
        : base(time)
    {
        _isMicrophone = isMicrophone;
        _onServer = OnServer;
        Start();
    }

    protected override void Hear()
    {
        var loop = NewLoop();
        var context = NewContext(ApiOf(loop), "Dashy");
        try
        {
            if (Connect(context, IntPtr.Zero, 0, IntPtr.Zero) < 0 || !Reach(loop, () => StateOfContext(context), ContextReady))
            {
                GiveUpOrWait($"There is no sound server ({ErrorOf(context)}).");
                return;
            }

            Record(loop, context);
        }
        finally
        {
            Disconnect(context);
            FreeContext(context);
            FreeLoop(loop);
        }
    }

    private static uint BytesOf(double seconds) => (uint)(Sound.Samples(seconds) * sizeof(float));

    private void Record(IntPtr loop, IntPtr context)
    {
        var stream = NewStream(context, "Captions", new Format { Kind = Float32, Rate = Sound.Rate, Channels = 1 }, IntPtr.Zero);
        try
        {
            var buffering = new Buffering { Longest = BytesOf(2), Target = uint.MaxValue, Before = uint.MaxValue, Smallest = uint.MaxValue, Piece = BytesOf(Interval.TotalSeconds) };
            var device = _isMicrophone ? "@DEFAULT_SOURCE@" : "@DEFAULT_MONITOR@";
            if (PulseInterop.Record(stream, device, buffering, SmallPieces) < 0 || !Reach(loop, () => StateOfStream(stream), StreamReady))
            {
                if (ErrorOf(context) == NoSuchDevice)
                {
                    // Nothing to hear with yet, such as a headset being connected.
                    Wait(DeviceCheck);
                    return;
                }

                GiveUpOrWait($"The sound server refused ({ErrorOf(context)}).");
                return;
            }

            _hasHeard = true;
            Follow(loop, context, stream);
        }
        finally
        {
            _ = StopRecording(stream);
            FreeStream(stream);
        }
    }

    private void Follow(IntPtr loop, IntPtr context, IntPtr stream)
    {
        _device = null;
        string? first = null;
        long next = 0;
        while (Wait(Interval))
        {
            if (!Handle(loop) || StateOfContext(context) != ContextReady || StateOfStream(stream) != StreamReady)
            {
                return;
            }

            Drain(stream);
            first ??= _device;
            if (_device != first)
            {
                return;
            }

            if (Environment.TickCount64 >= next)
            {
                next = Environment.TickCount64 + (long)DeviceCheck.TotalMilliseconds;
                if (AskServer(context, _onServer, IntPtr.Zero) is var asking && asking != IntPtr.Zero)
                {
                    FreeOperation(asking);
                }
            }
        }
    }

    /// <summary>The server may be starting again, which is no reason to stop at once.</summary>
    private void GiveUpOrWait(string problem)
    {
        if (!_hasHeard)
        {
            throw new IOException(problem);
        }

        _hasHeard = false;
        Wait(DeviceCheck);
    }

    /// <summary>States only grow, and the ones after the wanted one mean that it failed.</summary>
    private bool Reach(IntPtr loop, Func<int> state, int wanted)
    {
        var end = Environment.TickCount64 + (long)Patience.TotalMilliseconds;
        while (Handle(loop) && state() < wanted && Environment.TickCount64 < end && Wait(TimeSpan.FromMilliseconds(5)))
        {
        }

        return state() == wanted;
    }

    private static bool Handle(IntPtr loop)
    {
        int handled;
        do
        {
            handled = Turn(loop, 0, IntPtr.Zero);
        }
        while (handled > 0);
        return handled == 0;
    }

    private void Drain(IntPtr stream)
    {
        while (Waiting(stream) is var waiting && waiting > 0 && waiting != nuint.MaxValue && Peek(stream, out var data, out var size) >= 0 && size > 0)
        {
            var sound = new float[(int)size / sizeof(float)];
            if (data != IntPtr.Zero)
            {
                Marshal.Copy(data, sound, 0, sound.Length);
            }

            Add(sound);
            _ = Drop(stream);
        }
    }

    private void OnServer(IntPtr context, IntPtr info, IntPtr data)
    {
        if (info != IntPtr.Zero)
        {
            var server = Marshal.PtrToStructure<ServerInfo>(info);
            _device = Marshal.PtrToStringUTF8(_isMicrophone ? server.DefaultSource : server.DefaultSink);
        }
    }
}
