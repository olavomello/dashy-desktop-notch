using Dashy.Core.Calendar;

namespace Dashy.App.Hosting;

/// <param name="Failure">Why the events are not fresh. The events are then what was known before.</param>
internal sealed record CalendarReading(IReadOnlyList<CalendarEvent> Events, int Skipped, Exception? Failure = null);

/// <summary>Where the events come from. Used by one reading at a time.</summary>
internal interface ICalendarSource
{
    /// <summary>What to keep, encrypted, to use this source again.</summary>
    string Secret { get; }

    Task<CalendarReading> ReadAsync(DateTimeOffset from, DateTimeOffset to, TimeZoneInfo zone, CancellationToken cancel);

    /// <summary>The user no longer wants it.</summary>
    Task ForgetAsync();
}

/// <summary>A private iCal link.</summary>
internal sealed class LinkSource(Uri link, CalendarDownloader downloader) : ICalendarSource
{
    private static readonly TimeSpan ReadLimit = TimeSpan.FromSeconds(15);

    private IcsCalendar? _calendar;

    public string Secret => link.AbsoluteUri;

    public async Task<CalendarReading> ReadAsync(DateTimeOffset from, DateTimeOffset to, TimeZoneInfo zone, CancellationToken cancel)
    {
        Exception? failure = null;
        try
        {
            var text = await downloader.DownloadAsync(link, cancel);
            using var parseLimit = LimitReading(cancel);
            _calendar = IcsCalendar.Parse(text, parseLimit.Token);
        }
        catch (Exception e) when (_calendar is not null)
        {
            // The last content still tells what happens in the days that are coming closer.
            failure = e;
        }

        using var limit = LimitReading(cancel);
        return new CalendarReading(_calendar.Between(from, to, zone, limit.Token), _calendar.SkippedEvents, failure);
    }

    public Task ForgetAsync() => Task.CompletedTask;

    private static CancellationTokenSource LimitReading(CancellationToken cancel)
    {
        var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(ReadLimit);
        return limit;
    }
}

/// <summary>The main calendar of a Google account.</summary>
internal sealed class GoogleSource(string refreshToken, GoogleApi google, TimeProvider time) : ICalendarSource
{
    /// <summary>Tells this secret from a link.</summary>
    public const string Prefix = "google:";

    private static readonly TimeSpan Margin = TimeSpan.FromMinutes(1);

    private string? _access;
    private DateTimeOffset _expiresAt;

    public string Secret => Prefix + refreshToken;

    public async Task<CalendarReading> ReadAsync(DateTimeOffset from, DateTimeOffset to, TimeZoneInfo zone, CancellationToken cancel)
    {
        if (_access is null || time.GetUtcNow() >= _expiresAt)
        {
            (_access, var lifetime) = await google.GetAccessAsync(refreshToken, cancel);
            _expiresAt = time.GetUtcNow() + lifetime - Margin;
        }

        try
        {
            var read = await google.GetEventsAsync(_access, from, to, zone, cancel);
            return new CalendarReading(read.Events, read.Skipped);
        }
        catch
        {
            // It may have been refused, so the next attempt asks for a new one.
            _access = null;
            throw;
        }
    }

    public Task ForgetAsync() => google.RevokeAsync(refreshToken);
}
