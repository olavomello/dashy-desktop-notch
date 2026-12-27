namespace Dashy.Core.Media;

/// <summary>Tells whether a sound comes from the player that Windows names in a media session.</summary>
public static class PlayerMatch
{
    private const string Executable = ".exe";

    /// <param name="source">Such as "Spotify.exe", "Chrome" or "Publisher.App_id!App".</param>
    /// <param name="processName">Name of the process that makes the sound, without extension.</param>
    /// <param name="appId">What Windows calls that app, or null when it is not from a package.</param>
    public static bool IsSame(string source, string processName, string? appId)
    {
        if (source.Length == 0)
        {
            return false;
        }

        if (source.Contains('!', StringComparison.Ordinal))
        {
            return appId is not null && Same(PackageOf(source), PackageOf(appId));
        }

        // Browsers add the profile after a dot.
        var name = source.EndsWith(Executable, StringComparison.OrdinalIgnoreCase) ? source[..^Executable.Length] : source.Split('.')[0];
        return Same(name, processName);
    }

    private static string PackageOf(string appId) => appId.Split('!')[0];

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
