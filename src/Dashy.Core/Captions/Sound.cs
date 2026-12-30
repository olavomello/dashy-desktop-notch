namespace Dashy.Core.Captions;

/// <summary>Sound as it comes: one channel, <see cref="Sound.Rate"/> samples per second, from -1 to 1.</summary>
public interface ISoundSource : IDisposable
{
    /// <summary>What came since the last time.</summary>
    /// <exception cref="IOException">It cannot be heard.</exception>
    float[] Take();
}

public static class Sound
{
    public const int Rate = 16000;

    public static int Samples(double seconds) => (int)(seconds * Rate);
}

/// <summary>Fills with silence the moments in which nothing came, since a computer with nothing playing sends nothing.</summary>
/// <remarks>May be used from two threads: one adds and the other takes.</remarks>
public sealed class SteadySound
{
    /// <summary>Sound may arrive this late and still be put in its place.</summary>
    private static readonly int Slack = Sound.Samples(0.3);

    private readonly Lock _lock = new();
    private readonly TimeProvider _time;
    private readonly long _start;
    private readonly List<float> _waiting = [];
    private long _total;

    public SteadySound(TimeProvider time)
    {
        _time = time;
        _start = time.GetTimestamp();
    }

    public void Add(ReadOnlySpan<float> samples)
    {
        lock (_lock)
        {
            _waiting.AddRange(samples);
            _total += samples.Length;
        }
    }

    public float[] Take()
    {
        lock (_lock)
        {
            var missing = (long)(_time.GetElapsedTime(_start).TotalSeconds * Sound.Rate) - Slack - _total;
            if (missing > 0)
            {
                _waiting.AddRange(new float[missing]);
                _total += missing;
            }

            var taken = _waiting.ToArray();
            _waiting.Clear();
            return taken;
        }
    }
}

/// <summary>Many sources heard as one.</summary>
public sealed class SoundMixer(IReadOnlyList<ISoundSource> sources) : ISoundSource
{
    private readonly List<float>[] _waiting = [.. sources.Select(_ => new List<float>())];

    public float[] Take()
    {
        for (var i = 0; i < sources.Count; i++)
        {
            _waiting[i].AddRange(sources[i].Take());
        }

        var mixed = new float[_waiting.Min(w => w.Count)];
        foreach (var waiting in _waiting)
        {
            for (var i = 0; i < mixed.Length; i++)
            {
                mixed[i] += waiting[i];
            }

            waiting.RemoveRange(0, mixed.Length);
        }

        return Array.ConvertAll(mixed, sample => Math.Clamp(sample, -1, 1));
    }

    public void Dispose()
    {
        foreach (var source in sources)
        {
            source.Dispose();
        }
    }
}
