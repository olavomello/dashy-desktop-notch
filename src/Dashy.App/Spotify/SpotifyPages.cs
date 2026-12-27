namespace Dashy.App.Spotify;

/// <summary>Which pages may open inside the Spotify window. Everything else belongs in the browser.</summary>
internal static class SpotifyPages
{
    public static readonly Uri Home = new("https://open.spotify.com/");

    private static readonly string[] SignInHosts = ["accounts.google.com", "appleid.apple.com", "www.facebook.com", "m.facebook.com"];

    public static bool IsAllowed(Uri page) =>
        page.Scheme == Uri.UriSchemeHttps
        && (page.Host == "spotify.com"
            || page.Host.EndsWith(".spotify.com", StringComparison.Ordinal)
            || SignInHosts.Contains(page.Host));
}
