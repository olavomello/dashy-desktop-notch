using System.Net;
using System.Text.RegularExpressions;

namespace Dashy.Core.Calendar;

/// <summary>Finds the link to join a meeting. Only https links of known services count, since anyone can send an invitation.</summary>
internal static partial class MeetingLink
{
    private static readonly string[] Hosts =
    [
        "meet.google.com", "zoom.us", "teams.microsoft.com", "teams.live.com", "webex.com", "whereby.com",
    ];

    public static Uri? Find(params ReadOnlySpan<string> texts)
    {
        foreach (var text in texts)
        {
            foreach (var match in Links().EnumerateMatches(text))
            {
                var link = WebUtility.HtmlDecode(text.Substring(match.Index, match.Length)).TrimEnd('.', ',', ')', ';', '>');
                if (Uri.TryCreate(link, UriKind.Absolute, out var uri) && IsMeeting(uri))
                {
                    return uri;
                }
            }
        }

        return null;
    }

    private static bool IsMeeting(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttps
        && uri.UserInfo.Length == 0
        && uri.IsDefaultPort
        && uri.AbsolutePath.Length > 1
        && Hosts.Any(host => uri.Host == host || uri.Host.EndsWith("." + host, StringComparison.Ordinal));

    [GeneratedRegex("""https://[^\s"'<>\\]{1,2000}""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Links();
}
