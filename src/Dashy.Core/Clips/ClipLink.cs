namespace Dashy.Core.Clips;

/// <summary>Recognizes a text that is a web address and nothing else.</summary>
public static class ClipLink
{
    private const int LongestLink = 4096;

    public static Uri? TryParse(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length <= LongestLink
            && !trimmed.Any(char.IsWhiteSpace)
            && Uri.TryCreate(trimmed, UriKind.Absolute, out var address)
            && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp)
                ? address
                : null;
    }
}
