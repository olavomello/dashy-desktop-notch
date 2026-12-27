using System.ComponentModel;
using System.Diagnostics;
using Dashy.App.Hosting;

namespace Dashy.App.Shell;

internal static class Browser
{
    /// <summary>Opens a web page, or the Spotify app. False when the system could not.</summary>
    public static bool Open(Uri page, ErrorLog log)
    {
        if (page.Scheme != Uri.UriSchemeHttps && page != SpotifyLink.App)
        {
            throw new ArgumentException("Only https and Spotify are allowed.");
        }

        try
        {
            Process.Start(new ProcessStartInfo(page.AbsoluteUri) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            log.Write("open page", e);
            return false;
        }
    }
}
