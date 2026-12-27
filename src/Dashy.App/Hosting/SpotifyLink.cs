using System.Runtime.InteropServices;

namespace Dashy.App.Hosting;

/// <summary>
/// Opens Spotify. Nothing else is needed to control it: Windows tells what every player is playing, so there is
/// no account to connect.
/// </summary>
/// <param name="hasApp">Whether an installed app opens the link.</param>
/// <param name="open">Opens a link. False when it could not.</param>
internal sealed class SpotifyLink(Func<Uri, Task<bool>> hasApp, Func<Uri, bool> open, ErrorLog log)
{
    public static readonly Uri App = new("spotify:");
    public static readonly Uri Web = new("https://open.spotify.com/");

    /// <summary>Opens the installed app, or the web player when there is none. False when neither opened.</summary>
    public async Task<bool> OpenAsync() => (await HasAppAsync() && open(App)) || open(Web);

    private async Task<bool> HasAppAsync()
    {
        try
        {
            return await hasApp(App);
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Not knowing is no reason to give up: the web player works on every computer.
            log.Write("find spotify", e);
            return false;
        }
    }
}
