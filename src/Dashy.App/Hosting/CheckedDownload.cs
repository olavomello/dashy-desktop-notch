using System.IO;
using System.Net.Http;
using System.Security.Cryptography;

namespace Dashy.App.Hosting;

/// <summary>Downloads a file and keeps it only when it is exactly the published one.</summary>
internal static class CheckedDownload
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(30);

    /// <summary>Downloads the file, unless it is already there.</summary>
    /// <param name="progress">Gets how many bytes came.</param>
    /// <exception cref="InvalidDataException">What came is not what was published.</exception>
    public static async Task SaveAsync(HttpClient client, Uri address, long size, string sha256, string path, IProgress<long>? progress, CancellationToken cancel)
    {
        if (await MatchesAsync(path, size, sha256, cancel))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(Limit);
        var partial = path + ".part";
        using (var response = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, limit.Token))
        {
            response.EnsureSuccessStatusCode();
            await using var from = await response.Content.ReadAsStreamAsync(limit.Token);
            await using var to = File.Create(partial);
            await CopyAsync(from, to, size, progress, limit.Token);
        }

        if (!await MatchesAsync(partial, size, sha256, cancel))
        {
            File.Delete(partial);
            throw new InvalidDataException("The file is not the published one.");
        }

        File.Move(partial, path, overwrite: true);
    }

    /// <summary>Whether the file is exactly the published one.</summary>
    public static async Task<bool> MatchesAsync(string path, long size, string sha256, CancellationToken cancel)
    {
        if (new FileInfo(path) is not { Exists: true } file || file.Length != size)
        {
            return false;
        }

        await using var content = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(content, cancel)) == sha256;
    }

    /// <summary>Stops as soon as there is more than there should be.</summary>
    private static async Task CopyAsync(Stream from, Stream to, long size, IProgress<long>? progress, CancellationToken cancel)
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
            progress?.Report(total);
        }
    }
}
