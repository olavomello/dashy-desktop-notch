using System.Text.RegularExpressions;

namespace Dashy.Core.Captions;

/// <summary>What was said lately. Nothing older is kept.</summary>
public sealed partial class CaptionText
{
    private const int MaxLength = 1200;

    /// <summary>Text that is not going to change.</summary>
    public string Said { get; private set; } = "";

    /// <summary>The sentence that goes on.</summary>
    public string Saying { get; private set; } = "";

    public void Add(string text, bool isFinal)
    {
        text = Clean(text);
        if (!isFinal)
        {
            Saying = text;
            return;
        }

        Saying = "";
        Said = Said.Length == 0 || text.Length == 0 ? Said + text : $"{Said} {text}";
        if (Said.Length > MaxLength)
        {
            var from = Said.IndexOf(' ', Said.Length - MaxLength);
            Said = Said[(from + 1)..];
        }
    }

    /// <summary>Leaves out notes such as [Music], and the credits that models learned from films.</summary>
    internal static string Clean(string text)
    {
        text = Spaces().Replace(Notes().Replace(text, " "), " ").Trim();
        return text.Contains("amara.org", StringComparison.OrdinalIgnoreCase) || !text.Any(char.IsLetterOrDigit) ? "" : text;
    }

    [GeneratedRegex(@"\[[^\]]*\]|\([^)]*\)|\*[^*]*\*|[♪♫]")]
    private static partial Regex Notes();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
