using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Dashy.Core.Updates;

/// <summary>A published version, with the file for this system.</summary>
/// <param name="Sha256">In lower case hexadecimal.</param>
public sealed record AppRelease(Version Version, Uri File, long Size, string Sha256);

/// <summary>Reads the list of versions that GitHub gives.</summary>
public static partial class ReleaseFeed
{
    public const string Repository = "olavomello/dashy-desktop-notch";
    public const long MaxFileBytes = 300 * 1024 * 1024;

    public static readonly Uri Address = new($"https://api.github.com/repos/{Repository}/releases?per_page=10");

    /// <summary>The newest version after the current one. Null when there is none with a file that can be trusted.</summary>
    /// <param name="fileName">Name of the file for this system.</param>
    /// <exception cref="JsonException">The text is not a list of versions.</exception>
    public static AppRelease? FindNewer(string json, Version current, string fileName) =>
        (JsonSerializer.Deserialize<List<Entry>>(json) ?? [])
            .Where(e => !e.IsDraft)
            .Select(e => Read(e, fileName))
            .OfType<AppRelease>()
            .Where(r => r.Version > Normalize(current))
            .MaxBy(r => r.Version);

    /// <summary>With three numbers, as in the names of the versions.</summary>
    public static Version Normalize(Version version) => new(version.Major, version.Minor, Math.Max(version.Build, 0));

    private static AppRelease? Read(Entry entry, string fileName)
    {
        var file = entry.Files?.FirstOrDefault(f => f.Name == fileName);
        var name = VersionName().Match(entry.Tag ?? "");
        var digest = Digest().Match(file?.Digest ?? "");
        return file is { Size: > 0 and <= MaxFileBytes }
            && name.Success && digest.Success
            && Version.TryParse(name.Groups[1].Value, out var version)
            && Uri.TryCreate(file.Address, UriKind.Absolute, out var address)
            && address.AbsoluteUri == $"https://github.com/{Repository}/releases/download/{entry.Tag}/{fileName}"
            ? new AppRelease(version, address, file.Size, digest.Groups[1].Value)
            : null;
    }

    [GeneratedRegex(@"^v(\d{1,6}\.\d{1,6}\.\d{1,6})$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionName();

    [GeneratedRegex("^sha256:([0-9a-f]{64})$", RegexOptions.CultureInvariant)]
    private static partial Regex Digest();

    private sealed record Entry(
        [property: JsonPropertyName("tag_name")] string? Tag,
        [property: JsonPropertyName("draft")] bool IsDraft,
        [property: JsonPropertyName("assets")] IReadOnlyList<Asset>? Files);

    private sealed record Asset(
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("size")] long Size,
        [property: JsonPropertyName("digest")] string? Digest,
        [property: JsonPropertyName("browser_download_url")] string? Address);
}
