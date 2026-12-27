using System.IO;
using System.Net;
using System.Net.Http;
using Dashy.App.Hosting;
using Dashy.Core.Platform;

namespace Dashy.App.Tests.Hosting;

public sealed class CalendarSessionTests : IDisposable
{
    private const string Link = "https://exemplo.com/private-abc/basic.ics";
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly FakeServer _server = new();
    private readonly FakeSecrets _secrets = new();
    private readonly FakeTime _time = new();
    private readonly CalendarDownloader _downloader;
    private readonly CalendarSession _session;

    public CalendarSessionTests()
    {
        _downloader = new CalendarDownloader(_server);
        _session = Open();
    }

    private string LogPath => Path.Combine(_folder, "dashy.log");

    public void Dispose()
    {
        _session.Dispose();
        _downloader.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private CalendarSession Open() => new(_secrets, _downloader, null, _time, new ErrorLog(LogPath));

    [Fact]
    public async Task Shows_events_and_waits_before_asking_again()
    {
        Assert.Null(_session.SetLink($"  {Link} "));
        await _session.UpdateIfDueAsync();
        await _session.UpdateIfDueAsync();

        Assert.Equal("Reunião", Assert.Single(_session.Status.Events).Title);
        Assert.Equal(1, _server.Requests);

        _time.Now += CalendarSession.UpdateEvery;
        await _session.UpdateIfDueAsync();
        Assert.Equal(2, _server.Requests);
    }

    [Fact]
    public async Task Keeps_the_last_good_events_when_an_update_fails()
    {
        _session.SetLink(Link);
        await _session.UpdateIfDueAsync();
        var updatedAt = _session.Status.UpdatedAt;

        _server.Status = HttpStatusCode.NotFound;
        _time.Now += CalendarSession.UpdateEvery;
        await _session.UpdateIfDueAsync();

        Assert.True(_session.Status.HasFailed);
        Assert.Equal(updatedAt, _session.Status.UpdatedAt);
        Assert.Single(_session.Status.Events);

        _server.Status = HttpStatusCode.OK;
        _time.Now += CalendarSession.RetryAfter;
        await _session.UpdateIfDueAsync();
        Assert.False(_session.Status.HasFailed);
    }

    [Fact]
    public async Task A_page_that_is_not_a_calendar_is_a_failure()
    {
        _server.Content = "<html>private-abc</html>";
        _session.SetLink(Link);
        await _session.UpdateIfDueAsync();

        Assert.True(_session.Status.HasFailed);
        Assert.Null(_session.Status.UpdatedAt);
        Assert.DoesNotContain("private-abc", File.ReadAllText(LogPath));
    }

    [Fact]
    public async Task Refuses_too_much_content()
    {
        _server.Content = new string('x', CalendarDownloader.MaxBytes + 1);
        _session.SetLink(Link);
        await _session.UpdateIfDueAsync();

        Assert.True(_session.Status.HasFailed);
    }

    [Fact]
    public async Task An_answer_for_a_removed_link_is_ignored()
    {
        _server.Gate = new TaskCompletionSource();
        _session.SetLink(Link);
        var update = _session.UpdateIfDueAsync();
        Assert.Null(_session.Disconnect());
        _server.Gate.SetResult();
        await update;

        Assert.False(_session.IsConnected);
        Assert.Empty(_session.Status.Events);
        Assert.Null(_secrets.Value);
    }

    [Fact]
    public void Remembers_the_link()
    {
        _session.SetLink(Link);
        using var reopened = Open();

        Assert.True(reopened.IsConnected);
    }

    [Fact]
    public void Does_not_use_a_link_it_could_not_save()
    {
        _secrets.Error = new IOException();

        Assert.Equal(Strings.CalendarLinkNotSaved, _session.SetLink(Link));
        Assert.False(_session.IsConnected);
    }

    [Theory]
    [InlineData("http://exemplo.com/a.ics")]
    [InlineData("file:///C:/a.ics")]
    [InlineData("https://user:pass@exemplo.com/a.ics")] // security-check: ignore
    [InlineData("exemplo")]
    [InlineData("")]
    public void Refuses_unsafe_links(string link)
    {
        Assert.Equal(Strings.CalendarLinkInvalid, _session.SetLink(link));
        Assert.Null(_secrets.Value);
    }

    [Fact]
    public void Accepts_the_calendar_scheme_over_https() =>
        Assert.Equal("https://exemplo.com/a.ics", CalendarDownloader.ParseLink("webcal://exemplo.com/a.ics")?.AbsoluteUri);

    private sealed class FakeServer : HttpMessageHandler
    {
        public string Content { get; set; } =
            "BEGIN:VCALENDAR\nBEGIN:VEVENT\nUID:1\nSUMMARY:Reunião\nDTSTART:20270104T120000Z\nDTEND:20270104T130000Z\nEND:VEVENT\nEND:VCALENDAR";

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public TaskCompletionSource? Gate { get; set; }

        public int Requests { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (Gate is { } gate)
            {
                await gate.Task;
            }

            return new HttpResponseMessage(Status) { Content = new StringContent(Content) };
        }
    }

    private sealed class FakeSecrets : ISecretStore
    {
        public string? Value { get; private set; }

        public Exception? Error { get; set; }

        public string? Load() => Value;

        public void Save(string? secret) => Value = Error is null ? secret : throw Error;
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 4, 10, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
