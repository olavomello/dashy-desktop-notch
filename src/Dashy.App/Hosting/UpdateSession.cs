using System.IO;
using Dashy.Core.Storage;
using Dashy.Core.Updates;

namespace Dashy.App.Hosting;

/// <summary>Puts a downloaded version in the place of this one.</summary>
internal interface IUpdateInstaller
{
    /// <summary>The published file for this system.</summary>
    string FileName { get; }

    /// <summary>Starts the update. True when the app has to close now, for the update to end and open it again.</summary>
    Task<bool> InstallAsync(string file);
}

internal enum UpdateStep
{
    None,

    /// <summary>Downloaded and checked. The user has to update.</summary>
    Ready,
    Installing,

    /// <summary>It did not work, so the user may go on with this version for now.</summary>
    Failed,
}

/// <summary>Looks for new versions from time to time and downloads them. Used from the UI thread; the work runs elsewhere.</summary>
internal sealed class UpdateSession : IDisposable
{
    public static readonly TimeSpan CheckEvery = TimeSpan.FromHours(6);
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(30);

    private readonly UpdateDownloader _downloader;
    private readonly IUpdateInstaller _installer;
    private readonly Version _current;
    private readonly string _folder;
    private readonly TimeProvider _time;
    private readonly ErrorLog _log;
    private readonly CancellationTokenSource _closing = new();
    private DateTimeOffset _nextCheck;
    private AppRelease? _release;

    /// <param name="folder">Only for updates: it is emptied when they are done.</param>
    public UpdateSession(UpdateDownloader downloader, IUpdateInstaller installer, Version current, string folder, TimeProvider time, ErrorLog log)
    {
        (_downloader, _installer, _current, _folder, _time, _log) = (downloader, installer, ReleaseFeed.Normalize(current), folder, time, log);
        ForgetWhenDone();
    }

    public event EventHandler? Changed;

    /// <summary>The update is running and needs the app closed.</summary>
    public event EventHandler? ClosingNeeded;

    /// <summary>Mostly large files, so they do not follow the user to other computers.</summary>
    public static string DefaultFolder => Path.Combine(
        Environment.GetEnvironmentVariable(DataFolder.Variable) is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dashy"),
        "Updates");

    public UpdateStep Step { get; private set; }

    /// <summary>The version to update to.</summary>
    public Version? Version => _release?.Version;

    private string FilePath => Path.Combine(_folder, _installer.FileName);

    /// <summary>Which version was tried. It is still here after the app opens again.</summary>
    private string AttemptPath => Path.Combine(_folder, "attempt.txt");

    /// <summary>Looks for a new version when it is time to. Call it often: it does nothing in between.</summary>
    public async Task CheckIfDueAsync()
    {
        if (Step != UpdateStep.None || _time.GetUtcNow() < _nextCheck)
        {
            return;
        }

        // A long wait keeps other calls out until this one ends.
        _nextCheck = _time.GetUtcNow() + CheckEvery;
        try
        {
            _release = await Task.Run(() => FetchAsync(_closing.Token), CancellationToken.None);
        }
        catch (Exception e)
        {
            // Without a connection, or with something wrong in what came, it goes on with this version.
            if (!_closing.IsCancellationRequested)
            {
                _log.Write("look for updates", e);
            }

            _nextCheck = _time.GetUtcNow() + RetryAfter;
            return;
        }

        if (_release is { } release && !_closing.IsCancellationRequested)
        {
            GoTo(WasTried(release.Version) ? UpdateStep.Failed : UpdateStep.Ready);
        }
    }

    public async Task InstallAsync()
    {
        if (_release is not { } release || Step is not (UpdateStep.Ready or UpdateStep.Failed))
        {
            return;
        }

        GoTo(UpdateStep.Installing);
        try
        {
            if (!await UpdateDownloader.MatchesAsync(release, FilePath, _closing.Token))
            {
                throw new InvalidDataException("The file changed after the download.");
            }

            await File.WriteAllTextAsync(AttemptPath, release.Version.ToString(), _closing.Token);
            if (await _installer.InstallAsync(FilePath))
            {
                ClosingNeeded?.Invoke(this, EventArgs.Empty);
                return;
            }
        }
        catch (Exception e)
        {
            if (_closing.IsCancellationRequested)
            {
                return;
            }

            _log.Write("update", e);
        }

        GoTo(UpdateStep.Failed);
    }

    /// <summary>Goes on with this version until the next check. Only after a failure, so that nobody is locked out.</summary>
    public void Postpone()
    {
        if (Step == UpdateStep.Failed)
        {
            _nextCheck = _time.GetUtcNow() + CheckEvery;
            GoTo(UpdateStep.None);
        }
    }

    public void Dispose()
    {
        _closing.Cancel();
        _closing.Dispose();
    }

    private async Task<AppRelease?> FetchAsync(CancellationToken cancel)
    {
        var release = ReleaseFeed.FindNewer(await _downloader.ReadListAsync(cancel), _current, _installer.FileName);
        if (release is not null)
        {
            await _downloader.DownloadAsync(release, FilePath, cancel);
        }

        return release;
    }

    private void GoTo(UpdateStep step)
    {
        Step = step;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private bool WasTried(Version version)
    {
        try
        {
            return File.Exists(AttemptPath) && File.ReadAllText(AttemptPath).Trim() == version.ToString();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>This is the version it was updating to, so what was downloaded is no longer needed.</summary>
    private void ForgetWhenDone()
    {
        try
        {
            if (File.Exists(AttemptPath) && Version.TryParse(File.ReadAllText(AttemptPath).Trim(), out var tried) && tried <= _current)
            {
                Directory.Delete(_folder, recursive: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.Write("clean up update", e);
        }
    }
}
