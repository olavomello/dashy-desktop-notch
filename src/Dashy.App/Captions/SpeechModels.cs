using System.IO;
using System.Net.Http;
using Dashy.App.Hosting;
using Dashy.Core.Captions;

namespace Dashy.App.Captions;

/// <summary>The files that turn sound into text. They are downloaded once, when the user asks to listen.</summary>
internal sealed class SpeechModels : IDisposable
{
    private readonly HttpClient _client;
    private readonly string _folder;

    /// <param name="folder">Large files, so it should not follow the user to other computers.</param>
    public SpeechModels(HttpMessageHandler handler, string folder)
    {
        _folder = folder;
        _client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("Dashy");
    }

    public string PathOf(SpeechModel model) => Path.Combine(_folder, model.FileName);

    /// <summary>How much is still to download, in bytes. Files get their name only after they were checked.</summary>
    public long Missing(SpeechModelKind kind) => FilesOf(kind).Where(m => !File.Exists(PathOf(m))).Sum(m => m.Size);

    /// <param name="progress">From 0 to 1.</param>
    public async Task DownloadAsync(SpeechModelKind kind, IProgress<double> progress, CancellationToken cancel)
    {
        var files = FilesOf(kind);
        var total = (double)files.Sum(m => m.Size);
        long before = 0;
        foreach (var file in files)
        {
            var start = before;
            await CheckedDownload.SaveAsync(
                _client, file.Address, file.Size, file.Sha256, PathOf(file), new Direct(bytes => progress.Report((start + bytes) / total)), cancel);
            before += file.Size;
        }
    }

    public void Dispose() => _client.Dispose();

    private static SpeechModel[] FilesOf(SpeechModelKind kind) => [SpeechModel.Voice, SpeechModel.Of(kind)];

    /// <summary>Reports on the same thread. The one who shows it changes to its own.</summary>
    private sealed class Direct(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }
}
