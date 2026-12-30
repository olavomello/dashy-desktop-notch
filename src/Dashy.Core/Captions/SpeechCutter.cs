namespace Dashy.Core.Captions;

/// <summary>A part of a sound, in samples.</summary>
public readonly record struct SoundSpan(int Start, int End);

/// <summary>What to do with the sound that waits.</summary>
/// <param name="Read">The part to turn into text. Null when nobody speaks.</param>
/// <param name="IsFinal">False when the sentence goes on, so its text may still change.</param>
/// <param name="Done">How much of the sound is not needed anymore.</param>
public readonly record struct SpeechCut(SoundSpan? Read, bool IsFinal, int Done);

/// <summary>Cuts what is said where the speaker stops, since words cut in half are not understood.</summary>
public static class SpeechCutter
{
    /// <summary>Longer sentences are cut, or each reading would take too long.</summary>
    public static readonly int Longest = Sound.Samples(10);

    /// <summary>A sentence cut for its length keeps at least this much.</summary>
    private static readonly int Shortest = Sound.Samples(3);
    private static readonly int Pause = Sound.Samples(0.6);
    private static readonly int Lead = Sound.Samples(0.5);

    /// <param name="speech">Where somebody speaks, in order.</param>
    /// <param name="length">Of the sound that waits.</param>
    public static SpeechCut Cut(IReadOnlyList<SoundSpan> speech, int length)
    {
        if (speech.Count == 0)
        {
            // The start of a word may be there already.
            return new(null, false, Math.Max(length - Lead, 0));
        }

        var (start, end) = (speech[0].Start, Math.Min(speech[^1].End, length));
        if (length - end >= Pause)
        {
            return new(new(start, end), true, end);
        }

        if (length - start < Longest)
        {
            return new(new(start, length), false, 0);
        }

        // The last time the speaker took a breath.
        for (var i = speech.Count - 1; i > 0; i--)
        {
            if (speech[i - 1].End - start >= Shortest)
            {
                return new(new(start, speech[i - 1].End), true, speech[i - 1].End);
            }
        }

        return new(new(start, length), true, length);
    }
}
