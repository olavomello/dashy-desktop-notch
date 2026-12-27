using System.Globalization;
using System.IO;
using Dashy.Core.Clips;

namespace Dashy.App.Clips;

/// <summary>What a card says about a clip.</summary>
internal static class ClipText
{
    private const int LongestPreview = 400;

    /// <summary>The main words of the card.</summary>
    public static string TitleOf(Clip clip) => clip.Kind switch
    {
        ClipKind.Link => ClipLink.TryParse(clip.Text) is { } link ? HostOf(link) : clip.Text,
        ClipKind.Files => NameOf(clip.Paths[0]),
        ClipKind.Image => Strings.ClipImage,
        _ => Shorten(clip.Text.Trim()),
    };

    /// <summary>The words that go with the title. Empty when there is nothing to add.</summary>
    public static string DetailOf(Clip clip) => clip.Kind switch
    {
        ClipKind.Link => ClipLink.TryParse(clip.Text) is { } link ? Shorten(Uri.UnescapeDataString(link.PathAndQuery + link.Fragment).Trim('/')) : "",
        ClipKind.Files when clip.Paths.Count > 1 => string.Format(CultureInfo.InvariantCulture, Strings.ClipMoreFiles, clip.Paths.Count - 1),
        _ => "",
    };

    public static string AgeOf(DateTimeOffset copiedAt, DateTimeOffset now) => (now - copiedAt) switch
    {
        { TotalMinutes: < 1 } => Strings.ClipJustNow,
        { TotalHours: < 1 } age => Format(Strings.ClipMinutes, age.TotalMinutes),
        { TotalDays: < 1 } age => Format(Strings.ClipHours, age.TotalHours),
        var age => Format(Strings.ClipDays, age.TotalDays),
    };

    private static string Format(string text, double value) => string.Format(CultureInfo.InvariantCulture, text, (int)value);

    private static string HostOf(Uri link) => link.IdnHost.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? link.IdnHost[4..] : link.IdnHost;

    private static string NameOf(string path) =>
        Path.GetFileName(Path.TrimEndingDirectorySeparator(path)) is { Length: > 0 } name ? name : path;

    private static string Shorten(string text) => text.Length <= LongestPreview ? text : text[..LongestPreview];
}
