using System.ComponentModel;
using System.Diagnostics;
using Dashy.App.Hosting;

namespace Dashy.App.Shell;

internal static class Browser
{
    /// <summary>Opens a web page. False when the system could not.</summary>
    public static bool Open(Uri page, ErrorLog log)
    {
        if (page.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("Only https is allowed.");
        }

        return Start(page, log);
    }

    /// <summary>Opens a conversation in the app of its agent. False when that app is not installed.</summary>
    public static bool OpenChat(Uri chat, ErrorLog log)
    {
        if (chat.Scheme is not ("claude" or "codex"))
        {
            throw new ArgumentException("Only the apps of the agents are allowed.");
        }

        return Start(chat, log);
    }

    private static bool Start(Uri address, ErrorLog log)
    {
        try
        {
            Process.Start(new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            log.Write("open link", e);
            return false;
        }
    }
}
