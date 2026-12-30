namespace Dashy.Core.Prompter;

/// <param name="Paragraph">Which one it belongs to, from zero.</param>
/// <param name="Start">When it is said, counted in words of average length.</param>
public sealed record ScriptWord(string Text, int Paragraph, double Start);

/// <summary>A text to read aloud, with the time that each word takes.</summary>
public sealed class Script
{
    /// <summary>In characters. More than two hours of talk.</summary>
    public const int MaxLength = 120_000;

    private const double Base = 0.5;
    private const double PerLetter = 0.1;
    private const double Breath = 0.5;
    private const double Stop = 1;

    private Script(IReadOnlyList<ScriptWord> words) => Words = words;

    public IReadOnlyList<ScriptWord> Words { get; }

    /// <summary>In words of average length, so it is the number of words.</summary>
    public double Length => Words.Count;

    public static string Limit(string text) => text.Length <= MaxLength ? text : text[..MaxLength];

    public static Script Parse(string text)
    {
        var words = new List<(string Text, int Paragraph, double Weight)>();
        var paragraph = 0;
        foreach (var line in Limit(text).ReplaceLineEndings("\n").Split('\n'))
        {
            var found = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            words.AddRange(found.Select((w, i) => (w, paragraph, WeightOf(w, i == found.Length - 1))));
            paragraph += found.Length > 0 ? 1 : 0;
        }

        // The pauses are inside the pace: a minute at 130 is still 130 words.
        var scale = words.Count / Math.Max(words.Sum(w => w.Weight), 1);
        var start = 0.0;
        var timed = new List<ScriptWord>(words.Count);
        foreach (var (word, part, weight) in words)
        {
            timed.Add(new(word, part, start));
            start += weight * scale;
        }

        return new(timed);
    }

    /// <summary>The word said at a moment, or -1 when there is none.</summary>
    public int WordAt(double position)
    {
        var (low, high) = (0, Words.Count - 1);
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (Words[middle].Start <= position)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return Words.Count == 0 ? -1 : Math.Max(high, 0);
    }

    public TimeSpan TimeAt(int pace) => TimeSpan.FromMinutes(Length / pace);

    private static double WeightOf(string word, bool isLast)
    {
        var pause = isLast ? Stop
            : LastOf(word) switch
            {
                '.' or '!' or '?' or '…' or ':' => Stop,
                ',' or ';' or '–' or '—' or '-' => Breath,
                _ => 0,
            };
        return Base + (PerLetter * word.Count(char.IsLetterOrDigit)) + pause;
    }

    /// <summary>What ends the word, looking past quotes and brackets.</summary>
    private static char LastOf(string word) => word.TrimEnd('"', '\'', ')', '”', '’') is [.., var last] ? last : ' ';
}
