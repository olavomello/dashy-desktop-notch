using System.IO;
using System.Net.Http;

namespace Dashy.App.Hosting;

/// <summary>Downloads the calendar text, with limits on time and size. Its errors never carry the link.</summary>
internal sealed class CalendarDownloader : IDisposable
{
    public const int MaxBytes = 10 * 1024 * 1024;

    private readonly HttpClient _client;

    /// <param name="handler">Redirects from https to http are never followed by the default handler.</param>
    public CalendarDownloader(HttpMessageHandler handler) =>
        _client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = MaxBytes };

    /// <summary>The address to use, or null when it is not acceptable.</summary>
    public static Uri? ParseLink(string text)
    {
        var link = text.Trim();
        if (link.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase))
        {
            link = "https://" + link["webcal://".Length..];
        }

        return Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0
            ? uri
            : null;
    }

    /// <exception cref="HttpRequestException">The server refused, could not be reached or sent too much.</exception>
    /// <exception cref="OperationCanceledException">It took too long or was cancelled.</exception>
    public async Task<string> DownloadAsync(Uri link, CancellationToken cancel) =>
        link.Scheme == Uri.UriSchemeHttps
            ? await _client.GetStringAsync(link, cancel)
            : throw new ArgumentException("Only https is allowed.");

    public void Dispose() => _client.Dispose();
}
