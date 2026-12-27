using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using Dashy.App.Hosting;
using Dashy.Core.Platform;

namespace Dashy.App.Tests.Hosting;

public sealed class GoogleCalendarTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly FakeGoogle _server = new();
    private readonly FakeSecrets _secrets = new();
    private readonly FakeTime _time = new();
    private readonly GoogleApi _google;
    private readonly CalendarDownloader _downloader;
    private readonly CalendarSession _session;

    public GoogleCalendarTests()
    {
        _google = new GoogleApi(new GoogleClient("app", "exemplo"), _server);
        _downloader = new CalendarDownloader(_server);
        _session = Open(_google);
    }

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private string LogPath => Path.Combine(_folder, "dashy.log");

    public void Dispose()
    {
        _session.Dispose();
        _google.Dispose();
        _downloader.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private CalendarSession Open(GoogleApi? google) => new(_secrets, _downloader, google, _time, new ErrorLog(LogPath));

    /// <summary>Plays the browser and the user in it.</summary>
    private Func<Uri, bool> Browser(Func<string, string> answer) => page =>
    {
        var query = HttpUtility.ParseQueryString(page.Query);
        Assert.Equal("accounts.google.com", page.Host);
        Assert.Equal(GoogleApi.Scope, query["scope"]);
        _server.Challenge = query["code_challenge"];
        _ = Task.Run(async () =>
        {
            using var http = new HttpClient();
            _ = await http.GetAsync(query["redirect_uri"] + "?code=falso&state=errado", Cancel);
            _ = await http.GetAsync(query["redirect_uri"] + "?" + answer(query["state"]!), Cancel);
        }, Cancel);
        return true;
    };

    [Fact]
    public async Task Signing_in_gives_a_lasting_token()
    {
        var token = await GoogleSignIn.RunAsync(_google, Browser(state => $"code=certo&state={state}"), Cancel);

        Assert.Equal("duradouro", token);
    }

    [Fact]
    public async Task Refusing_gives_nothing() =>
        Assert.Null(await GoogleSignIn.RunAsync(_google, Browser(state => $"error=access_denied&state={state}"), Cancel));

    [Fact]
    public async Task Signing_in_without_the_calendar_permission_gives_nothing()
    {
        _server.GrantedScope = "openid";

        Assert.Null(await GoogleSignIn.RunAsync(_google, Browser(state => $"code=certo&state={state}"), Cancel));
    }

    [Fact]
    public async Task Giving_up_stops_waiting()
    {
        using var cancel = new CancellationTokenSource();
        var signIn = GoogleSignIn.RunAsync(_google, _ => true, cancel.Token);
        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => signIn);
    }

    [Fact]
    public async Task A_finished_sign_in_connects_the_calendar()
    {
        using var signIn = SignIn(Browser(state => $"code=certo&state={state}"));
        var finished = 0;
        signIn.Finished += (_, _) => finished++;

        await signIn.StartAsync();

        Assert.True(_session.IsConnected);
        Assert.Null(signIn.Problem);
        Assert.False(signIn.IsRunning);
        Assert.Equal(1, finished);
    }

    [Fact]
    public async Task A_refused_sign_in_tells_why()
    {
        using var signIn = SignIn(Browser(state => $"error=access_denied&state={state}"));

        await signIn.StartAsync();

        Assert.False(_session.IsConnected);
        Assert.Equal(Strings.SignInRefused, signIn.Problem);
    }

    [Fact]
    public async Task A_cancelled_sign_in_says_nothing_and_can_start_again()
    {
        using var signIn = SignIn(_ => true);
        signIn.Finished += (_, _) => Assert.Fail("There is no result to show.");
        var running = signIn.StartAsync();
        Assert.True(signIn.IsRunning);

        signIn.Cancel();
        await running;

        Assert.False(signIn.IsRunning);
        Assert.Null(signIn.Problem);
    }

    [Fact]
    public async Task Shows_events_from_every_page_and_reuses_the_access()
    {
        Assert.Null(_session.SetGoogle("duradouro"));
        await _session.UpdateIfDueAsync();
        Assert.Equal(["a", "b"], _session.Status.Events.Select(e => e.Title));

        _time.Now += CalendarSession.UpdateEvery;
        await _session.UpdateIfDueAsync();
        Assert.Equal(1, _server.AccessRequests);

        _time.Now += TimeSpan.FromHours(1);
        await _session.UpdateIfDueAsync();
        Assert.Equal(2, _server.AccessRequests);
        Assert.False(_session.Status.HasFailed);
    }

    [Fact]
    public async Task Asks_to_sign_in_again_when_the_access_was_removed()
    {
        _server.IsRevoked = true;
        _session.SetGoogle("duradouro");
        await _session.UpdateIfDueAsync();

        Assert.True(_session.Status.NeedsSignIn);
        Assert.DoesNotContain("duradouro", File.ReadAllText(LogPath));
    }

    [Fact]
    public void Remembers_the_account_but_only_in_builds_that_can_sign_in()
    {
        _session.SetGoogle("duradouro");
        using var again = Open(_google);
        using var without = Open(null);

        Assert.True(again.IsConnected);
        Assert.False(without.IsConnected);
    }

    [Fact]
    public void Disconnecting_ends_the_access_at_Google_but_signing_in_again_does_not()
    {
        _session.SetGoogle("antigo");
        _session.SetGoogle("duradouro");
        Assert.Null(_server.Revoked);

        _session.Disconnect();
        Assert.Equal("duradouro", _server.Revoked);
        Assert.Null(_secrets.Value);
    }

    [Fact]
    public void Reads_the_file_given_by_Google()
    {
        using var file = new MemoryStream("""{ "installed": { "client_id": "a", "client_secret": "b", "x": 1 } }"""u8.ToArray());
        using var other = new MemoryStream("{}"u8.ToArray());

        Assert.Equal(new GoogleClient("a", "b"), GoogleClient.Parse(file));
        Assert.Null(GoogleClient.Parse(other));
    }

    private SignInSession SignIn(Func<Uri, bool> browser) => new(_session, browser, new ErrorLog(Path.Combine(_folder, "dashy.log")));

    private sealed class FakeGoogle : HttpMessageHandler
    {
        public string? Challenge { get; set; }

        public string GrantedScope { get; set; } = "openid " + GoogleApi.Scope;

        public bool IsRevoked { get; set; }

        public string? Revoked { get; private set; }

        public int AccessRequests { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = HttpUtility.ParseQueryString(request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            var (status, text) = request.RequestUri!.AbsolutePath switch
            {
                "/token" when IsRevoked => (HttpStatusCode.BadRequest, """{ "error": "invalid_grant" }"""),
                "/token" when body["grant_type"] == "authorization_code" => Redeem(body["code"], body["code_verifier"]!),
                "/token" => Refresh(body["refresh_token"]),
                "/revoke" => Revoke(body["token"]!),
                _ => Events(request),
            };
            return new HttpResponseMessage(status) { Content = new StringContent(text) };
        }

        private (HttpStatusCode Status, string Text) Redeem(string? code, string verifier)
        {
            var challenge = Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return code == "certo" && challenge == Challenge
                ? (HttpStatusCode.OK, $$"""{ "refresh_token": "duradouro", "scope": "{{GrantedScope}}" }""")
                : (HttpStatusCode.Unauthorized, "{}");
        }

        private (HttpStatusCode Status, string Text) Refresh(string? token)
        {
            AccessRequests++;
            return token == "duradouro"
                ? (HttpStatusCode.OK, """{ "access_token": "curto", "expires_in": 3599 }""")
                : (HttpStatusCode.Unauthorized, "{}");
        }

        private (HttpStatusCode Status, string Text) Revoke(string token)
        {
            Revoked = token;
            return (HttpStatusCode.OK, "{}");
        }

        private static (HttpStatusCode Status, string Text) Events(HttpRequestMessage request)
        {
            if (request.Headers.Authorization?.Parameter != "curto")
            {
                return (HttpStatusCode.Unauthorized, "{}");
            }

            var isSecond = request.RequestUri!.Query.Contains("pageToken=p2", StringComparison.Ordinal);
            var item = $$"""{ "summary": "{{(isSecond ? "b" : "a")}}", "start": { "date": "2027-01-05" }, "end": { "date": "2027-01-06" } }""";
            return (HttpStatusCode.OK, $$"""{ "items": [{{item}}]{{(isSecond ? "" : """, "nextPageToken": "p2" """)}} }""");
        }
    }

    private sealed class FakeSecrets : ISecretStore
    {
        public string? Value { get; private set; }

        public string? Load() => Value;

        public void Save(string? secret) => Value = secret;
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 4, 10, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
