using System.IO;
using Dashy.Core.Calendar;
using Dashy.Core.Platform;

namespace Dashy.App.Hosting;

/// <summary>What is known about the calendar right now.</summary>
/// <param name="Events">Events of the coming days. They stay when an update fails.</param>
/// <param name="UpdatedAt">When they were downloaded. Null before the first success.</param>
/// <param name="HasFailed">The last update failed.</param>
/// <param name="SkippedEvents">Events that could not be understood.</param>
/// <param name="NeedsSignIn">Only the user can fix the failure, by signing in again.</param>
internal sealed record CalendarStatus(
    IReadOnlyList<CalendarEvent> Events, DateTimeOffset? UpdatedAt, bool HasFailed, int SkippedEvents, bool NeedsSignIn = false)
{
    public static readonly CalendarStatus Empty = new([], null, HasFailed: false, 0);
}

/// <summary>Holds the connected calendar and keeps the events fresh. Used from the UI thread; the work runs elsewhere.</summary>
internal sealed class CalendarSession : IDisposable
{
    public static readonly TimeSpan UpdateEvery = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(2);

    private readonly ISecretStore _secrets;
    private readonly CalendarDownloader _downloader;
    private readonly TimeProvider _time;
    private readonly ErrorLog _log;
    private CancellationTokenSource _work = new();
    private ICalendarSource? _source;
    private DateTimeOffset _nextUpdate;

    /// <param name="google">Null when this build cannot sign in to Google.</param>
    public CalendarSession(ISecretStore secrets, CalendarDownloader downloader, GoogleApi? google, TimeProvider time, ErrorLog log)
    {
        (_secrets, _downloader, Google, _time, _log) = (secrets, downloader, google, time, log);
        _source = secrets.Load() is { } saved ? Restore(saved) : null;
    }

    public event EventHandler? Changed;

    public GoogleApi? Google { get; }

    public bool IsConnected => _source is not null;

    public CalendarStatus Status { get; private set; } = CalendarStatus.Empty;

    /// <summary>Saves a new link. Returns a message for the user when something failed.</summary>
    public string? SetLink(string text) =>
        CalendarDownloader.ParseLink(text) is { } link ? Replace(new LinkSource(link, _downloader)) : Strings.CalendarLinkInvalid;

    /// <summary>Uses the account of a finished sign-in. Returns a message for the user when something failed.</summary>
    public string? SetGoogle(string refreshToken) => Replace(new GoogleSource(refreshToken, Google!, _time));

    public string? Disconnect() => Replace(null);

    /// <summary>Updates when it is time to. Call it often: it does nothing in between.</summary>
    public async Task UpdateIfDueAsync()
    {
        if (_source is not { } source || _time.GetUtcNow() < _nextUpdate)
        {
            return;
        }

        // A long wait keeps other calls out until this one ends.
        _nextUpdate = _time.GetUtcNow() + UpdateEvery;
        var cancel = _work.Token;
        var before = Status;
        var status = await Task.Run(() => UpdateAsync(source, before, cancel), CancellationToken.None);
        if (cancel.IsCancellationRequested)
        {
            return;
        }

        _nextUpdate = _time.GetUtcNow() + (status.HasFailed ? RetryAfter : UpdateEvery);
        Status = status;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _work.Cancel();
        _work.Dispose();
    }

    private async Task<CalendarStatus> UpdateAsync(ICalendarSource source, CalendarStatus before, CancellationToken cancel)
    {
        try
        {
            var now = _time.GetUtcNow();
            var reading = await source.ReadAsync(now, now + Agenda.Horizon, _time.LocalTimeZone, cancel);
            if (reading.Failure is { } failure)
            {
                LogUnlessCancelled(failure, cancel);
                return new CalendarStatus(reading.Events, before.UpdatedAt, HasFailed: true, reading.Skipped);
            }

            return new CalendarStatus(reading.Events, _time.GetUtcNow(), HasFailed: false, reading.Skipped);
        }
        catch (Exception e)
        {
            // The content comes from outside, and nothing in it may take the app down.
            LogUnlessCancelled(e, cancel);
            return before with { HasFailed = true, NeedsSignIn = e is SignInExpiredException };
        }
    }

    private ICalendarSource? Restore(string saved) =>
        saved.StartsWith(GoogleSource.Prefix, StringComparison.Ordinal)
            ? Google is null ? null : new GoogleSource(saved[GoogleSource.Prefix.Length..], Google, _time)
            : CalendarDownloader.ParseLink(saved) is { } link ? new LinkSource(link, _downloader) : null;

    private async void Forget(ICalendarSource source)
    {
        try
        {
            await source.ForgetAsync();
        }
        catch (Exception e)
        {
            // It is already gone from this computer. The user can also remove the access in the Google account.
            _log.Write("forget calendar", e);
        }
    }

    private void LogUnlessCancelled(Exception error, CancellationToken cancel)
    {
        if (!cancel.IsCancellationRequested)
        {
            _log.Write("calendar", error);
        }
    }

    private string? Replace(ICalendarSource? source)
    {
        try
        {
            _secrets.Save(source?.Secret);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.Write("save calendar link", e);
            return Strings.CalendarLinkNotSaved;
        }

        // Google forgets the app as a whole, so after signing in again that would also end the new access.
        if (_source is { } old && source is not GoogleSource)
        {
            Forget(old);
        }

        // Whatever is still running belongs to the old calendar.
        _work.Cancel();
        _work.Dispose();
        _work = new CancellationTokenSource();
        (_source, _nextUpdate, Status) = (source, default, CalendarStatus.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
        return null;
    }
}
