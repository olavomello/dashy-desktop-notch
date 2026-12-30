namespace Dashy.Core.Captions;

/// <summary>Brings sound of any rate to <see cref="Sound.Rate"/>, piece by piece. Use it from one thread.</summary>
public sealed class SoundRate
{
    /// <summary>How many waves of the filter go to each side. More is sharper and slower.</summary>
    private const int Waves = 12;

    /// <summary>Sounds higher than the new rate can hold would come back as others, so they are left out.</summary>
    private const double Kept = 0.92;

    private readonly int _from;
    private readonly int _step;
    private readonly int _phases;
    private readonly float[][] _filters;
    private readonly List<float> _waiting = [];

    /// <summary>Where the next sample is, in parts of an incoming one.</summary>
    private long _next;

    /// <param name="from">Samples per second of what comes.</param>
    public SoundRate(int from)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(from, 1000);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(from, 1_000_000);
        _from = from;
        var common = (int)System.Numerics.BigInteger.GreatestCommonDivisor(from, Sound.Rate);
        (_step, _phases) = (from / common, Sound.Rate / common);
        var width = Kept * Math.Min(1.0, (double)Sound.Rate / from);
        var reach = (int)Math.Ceiling(Waves / width);
        _filters = [.. Enumerable.Range(0, _phases).Select(p => FilterFor((double)p / _phases, reach, width))];

        // Silence before the first sample, so it has something on both sides.
        _waiting.AddRange(new float[reach - 1]);
    }

    public float[] Convert(ReadOnlySpan<float> sound)
    {
        if (_from == Sound.Rate)
        {
            return sound.ToArray();
        }

        _waiting.AddRange(sound);
        var size = _filters[0].Length;
        var converted = new List<float>((int)((long)sound.Length * _phases / _step) + 1);
        var waiting = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_waiting);
        while ((_next / _phases) + size <= waiting.Length)
        {
            var filter = _filters[_next % _phases];
            var part = waiting.Slice((int)(_next / _phases), size);
            var sum = 0f;
            for (var i = 0; i < size; i++)
            {
                sum += part[i] * filter[i];
            }

            converted.Add(sum);
            _next += _step;
        }

        var used = (int)Math.Min(_next / _phases, _waiting.Count);
        _waiting.RemoveRange(0, used);
        _next -= (long)used * _phases;
        return [.. converted];
    }

    /// <param name="offset">Of the new sample after an incoming one, from 0 to 1.</param>
    private static float[] FilterFor(double offset, int reach, double width)
    {
        var filter = new double[2 * reach];
        for (var i = 0; i < filter.Length; i++)
        {
            var distance = i - (reach - 1) - offset;
            var fade = 0.5 + (0.5 * Math.Cos(Math.PI * Math.Clamp(distance / reach, -1, 1)));
            var angle = Math.PI * distance * width;
            filter[i] = fade * (Math.Abs(angle) < 1e-9 ? 1 : Math.Sin(angle) / angle);
        }

        var total = filter.Sum();
        return [.. filter.Select(f => (float)(f / total))];
    }
}
