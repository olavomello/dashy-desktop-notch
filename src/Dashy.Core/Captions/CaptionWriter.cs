namespace Dashy.Core.Captions;

/// <summary>Turns speech into text, on this computer.</summary>
public interface ISpeechReader : IDisposable
{
    /// <summary>Where somebody speaks, in order.</summary>
    IReadOnlyList<SoundSpan> FindSpeech(float[] sound);

    string Read(float[] speech, CancellationToken cancel);
}

/// <summary>Listens and keeps the captions up to date. Sound stays in memory only until it is read.</summary>
public sealed class CaptionWriter(ISoundSource source, ISpeechReader reader, TimeProvider time)
{
    /// <summary>A computer that cannot keep up skips to what is said now.</summary>
    private static readonly int MostWaiting = Sound.Samples(25);

    /// <summary>Reading again for less than this only keeps the computer busy.</summary>
    private const double WorthReading = 1;

    /// <summary>Slow computers rest between readings, so the meeting itself goes on well.</summary>
    private const double RestAfterReading = 1.5;

    private readonly CaptionText _text = new();
    private float[] _waiting = [];
    private int _read;
    private double _secondsToWait = WorthReading;

    /// <summary>Does what there is to do now.</summary>
    /// <returns>What was said and what is being said, or null when nothing changed.</returns>
    public (string Said, string Saying)? Write(CancellationToken cancel)
    {
        _waiting = [.. _waiting, .. source.Take()];
        if (_waiting.Length > MostWaiting)
        {
            _waiting = _waiting[^SpeechCutter.Longest..];
            _read = 0;
        }

        if (_waiting.Length - _read < Sound.Samples(_secondsToWait))
        {
            return null;
        }

        var cut = SpeechCutter.Cut(reader.FindSpeech(_waiting), _waiting.Length);
        if (cut.Read is { } span)
        {
            var start = time.GetTimestamp();
            _text.Add(reader.Read(_waiting[span.Start..span.End], cancel), cut.IsFinal);
            _secondsToWait = Math.Max(time.GetElapsedTime(start).TotalSeconds * RestAfterReading, WorthReading);
        }

        _waiting = _waiting[cut.Done..];
        _read = cut.Read is null ? 0 : _waiting.Length;
        return cut.Read is null ? null : (_text.Said, _text.Saying);
    }
}
