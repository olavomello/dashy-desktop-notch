using System.IO;
using Dashy.Core.Calendar;
using Dashy.Core.Platform;

namespace Dashy.App.Hosting;

/// <summary>What is known about the calendar right now.</summary>
/// <param name="Events">Events of the coming days. They stay when an update fails.</param>
/// <param name="UpdatedAt">When they were downloaded. Null before the first success.</param>
/// <param name="HasFailed">The last update failed.</param>
/// <param name="SkippedEvents">Events that could not be understood.</param>
internal sealed record CalendarStatus(
    IReadOnlyList<CalendarEvent> Events, DateTimeOffset? UpdatedAt, bool HasFailed, int SkippedEvents)
{
    public static readonly CalendarStatus Empty = new([], null, HasFailed: false, 0);
}

/// <summary>Holds the calendar link and keeps the events fresh. Used from the UI thread; the work runs elsewhere.</summary>
internal sealed class CalendarSession : IDisposable
{
    public static readonly TimeSpan UpdateEvery = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan ReadLimit = TimeSpan.FromSeconds(15);

    private readonly ISecretStore _secrets;
    private readonly CalendarDownloader _downloader;
    private readonly TimeProvider _time;
    private readonly ErrorLog _log;
    private CancellationTokenSource _work = new();
    private Uri? _link;
    private IcsCalendar? _calendar;
    private DateTimeOffset _nextUpdate;

    public CalendarSession(ISecretStore secrets, CalendarDownloader downloader, TimeProvider time, ErrorLog log)
    {
        (_secrets, _downloader, _time, _log) = (secrets, downloader, time, log);
        _link = secrets.Load() is { } saved ? CalendarDownloader.ParseLink(saved) : null;
    }

    public event EventHandler? Changed;

    public bool HasLink => _link is not null;

    public CalendarStatus Status { get; private set; } = CalendarStatus.Empty;

    /// <summary>Saves a new link. Returns a message for the user when something failed.</summary>
    public string? SetLink(string text) =>
        CalendarDownloader.ParseLink(text) is { } link ? Replace(link) : Strings.CalendarLinkInvalid;

    public string? RemoveLink() => Replace(null);

    /// <summary>Updates when it is time to. Call it often: it does nothing in between.</summary>
    public async Task UpdateIfDueAsync()
    {
        if (_link is not { } link || _time.GetUtcNow() < _nextUpdate)
        {
            return;
        }

        // A long wait keeps other calls out until this one ends.
        _nextUpdate = _time.GetUtcNow() + UpdateEvery;
        var cancel = _work.Token;
        var (known, before) = (_calendar, Status);
        var (calendar, status) = await Task.Run(() => UpdateAsync(link, known, before, cancel), CancellationToken.None);
        if (cancel.IsCancellationRequested)
        {
            return;
        }

        _nextUpdate = _time.GetUtcNow() + (status.HasFailed ? RetryAfter : UpdateEvery);
        (_calendar, Status) = (calendar, status);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _work.Cancel();
        _work.Dispose();
    }

    private async Task<(IcsCalendar? Calendar, CalendarStatus Status)> UpdateAsync(
        Uri link, IcsCalendar? calendar, CalendarStatus before, CancellationToken cancel)
    {
        var updatedAt = before.UpdatedAt;
        var hasFailed = false;
        try
        {
            var text = await _downloader.DownloadAsync(link, cancel);
            using var limit = LimitReading(cancel);
            calendar = IcsCalendar.Parse(text, limit.Token);
            updatedAt = _time.GetUtcNow();
        }
        catch (Exception e)
        {
            // The content comes from outside, and nothing in it may take the app down.
            hasFailed = true;
            LogUnlessCancelled(e, cancel);
        }

        try
        {
            // Also after a failure, because the days go by.
            using var limit = LimitReading(cancel);
            var now = _time.GetUtcNow();
            var events = calendar?.Between(now, now + Agenda.Horizon, _time.LocalTimeZone, limit.Token) ?? [];
            return (calendar, new CalendarStatus(events, updatedAt, hasFailed, calendar?.SkippedEvents ?? 0));
        }
        catch (Exception e)
        {
            LogUnlessCancelled(e, cancel);
            return (calendar, before with { HasFailed = true });
        }
    }

    private static CancellationTokenSource LimitReading(CancellationToken cancel)
    {
        var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(ReadLimit);
        return limit;
    }

    private void LogUnlessCancelled(Exception error, CancellationToken cancel)
    {
        if (!cancel.IsCancellationRequested)
        {
            _log.Write("calendar", error);
        }
    }

    private string? Replace(Uri? link)
    {
        try
        {
            _secrets.Save(link?.AbsoluteUri);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.Write("save calendar link", e);
            return Strings.CalendarLinkNotSaved;
        }

        // Whatever is still running belongs to the old link.
        _work.Cancel();
        _work.Dispose();
        _work = new CancellationTokenSource();
        (_link, _calendar, _nextUpdate, Status) = (link, null, default, CalendarStatus.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
        return null;
    }
}
