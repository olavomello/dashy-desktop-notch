using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using Dashy.Core.Updates;

namespace Dashy.App.Hosting;

/// <summary>Reads the published versions and downloads their files. It sends nothing about the user.</summary>
internal sealed class UpdateDownloader : IDisposable
{
    private const int MaxListBytes = 5 * 1024 * 1024;
    private static readonly TimeSpan DownloadLimit = TimeSpan.FromMinutes(30);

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
    public async Task DownloadAsync(AppRelease release, string path, CancellationToken cancel)
    {
        if (await MatchesAsync(release, path, cancel))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(DownloadLimit);
        var partial = path + ".part";
        using (var response = await _client.GetAsync(release.File, HttpCompletionOption.ResponseHeadersRead, limit.Token))
        {
            response.EnsureSuccessStatusCode();
            await using var from = await response.Content.ReadAsStreamAsync(limit.Token);
            await using var to = File.Create(partial);
            await CopyAsync(from, to, release.Size, limit.Token);
        }

        if (!await MatchesAsync(release, partial, cancel))
        {
            File.Delete(partial);
            throw new InvalidDataException("The file is not the published one.");
        }

        File.Move(partial, path, overwrite: true);
    }

    /// <summary>Whether the file is exactly the published one.</summary>
    public static async Task<bool> MatchesAsync(AppRelease release, string path, CancellationToken cancel)
    {
        if (new FileInfo(path) is not { Exists: true } file || file.Length != release.Size)
        {
            return false;
        }

        await using var content = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(content, cancel)) == release.Sha256;
    }

    public void Dispose() => _client.Dispose();

    /// <summary>Stops as soon as there is more than there should be.</summary>
    private static async Task CopyAsync(Stream from, Stream to, long size, CancellationToken cancel)
    {
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await from.ReadAsync(buffer, cancel)) > 0)
        {
            total += read;
            if (total > size)
            {
                throw new InvalidDataException("The file is larger than the published one.");
            }

            await to.WriteAsync(buffer.AsMemory(0, read), cancel);
        }
    }
}
