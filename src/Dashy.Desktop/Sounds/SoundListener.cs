using Dashy.Core.Captions;

namespace Dashy.Desktop.Sounds;

/// <summary>Hears on a thread of its own, and goes on when another device is chosen.</summary>
internal abstract class SoundListener : ISoundSource
{
    protected static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);
    protected static readonly TimeSpan DeviceCheck = TimeSpan.FromSeconds(2);

    private readonly ManualResetEventSlim _closing = new();
    private readonly SteadySound _sound;
    private readonly Thread _thread;
    private volatile Exception? _problem;

    protected SoundListener(TimeProvider time)
    {
        _sound = new SteadySound(time);
        _thread = new Thread(Run) { IsBackground = true, Name = "Sound" };
    }

    /// <summary>Of what the computer plays and, when asked, of the microphone.</summary>
    public static ISoundSource ForThisSystem(bool hearsMicrophone, TimeProvider time) =>
        hearsMicrophone ? new SoundMixer([Open(false, time), Open(true, time)]) : Open(false, time);

    public float[] Take() => _problem is { } problem ? throw new IOException("It cannot be heard.", problem) : _sound.Take();

    public void Dispose()
    {
        _closing.Set();
        _thread.Join();
        _closing.Dispose();
    }

    protected void Start() => _thread.Start();

    /// <summary>Listens until it is closed, another device is chosen, or this one is gone.</summary>
    protected abstract void Hear();

    /// <summary>False when it is time to close.</summary>
    protected bool Wait(TimeSpan time) => !_closing.Wait(time);

    protected void Add(ReadOnlySpan<float> sound) => _sound.Add(sound);

    private static SoundListener Open(bool isMicrophone, TimeProvider time) =>
        OperatingSystem.IsMacOS() ? new MacSound(isMicrophone, time)
        : OperatingSystem.IsLinux() ? new PulseSound(isMicrophone, time)
        : throw new PlatformNotSupportedException();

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
}
