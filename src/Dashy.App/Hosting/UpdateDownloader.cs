using System.IO;
using System.Net.Http;
using Dashy.Core.Updates;

namespace Dashy.App.Hosting;

/// <summary>Reads the published versions and downloads their files. It sends nothing about the user.</summary>
internal sealed class UpdateDownloader : IDisposable
{
    private const int MaxListBytes = 5 * 1024 * 1024;

    private readonly HttpClient _client;

    /// <param name="handler">Redirects from https to http are never followed by the default handler.</param>
    public UpdateDownloader(HttpMessageHandler handler)
    {
        _client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = MaxListBytes };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("Dashy"); // GitHub refuses requests without a name.
    }

    /// <exception cref="HttpRequestException">The server refused or could not be reached.</exception>
    public Task<string> ReadListAsync(CancellationToken cancel) => _client.GetStringAsync(ReleaseFeed.Address, cancel);

    /// <summary>Downloads the file, unless it is already there.</summary>
    /// <exception cref="InvalidDataException">What came is not what was published.</exception>
    public Task DownloadAsync(AppRelease release, string path, CancellationToken cancel) =>
        CheckedDownload.SaveAsync(_client, release.File, release.Size, release.Sha256, path, progress: null, cancel);

    /// <summary>Whether the file is exactly the published one.</summary>
    public static Task<bool> MatchesAsync(AppRelease release, string path, CancellationToken cancel) =>
        CheckedDownload.MatchesAsync(path, release.Size, release.Sha256, cancel);

    public void Dispose() => _client.Dispose();
}
