using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dashy.App.Hosting;
using Dashy.App.Shell;
using Dashy.Core.Updates;

namespace Dashy.App.Tests.Hosting;

public sealed class UpdateSessionTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly FakeServer _server = new();
    private readonly FakeInstaller _installer = new();
    private readonly FakeTime _time = new();
    private readonly UpdateDownloader _downloader;
    private readonly UpdateSession _session;
    private int _closings;

    public UpdateSessionTests()
    {
        _downloader = new UpdateDownloader(_server);
        _session = Open(new Version(0, 2, 0, 0));
    }

    private string Updates => Path.Combine(_folder, "Updates");

    private string FilePath => Path.Combine(Updates, _installer.FileName);

    public void Dispose()
    {
        _session.Dispose();
        _downloader.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task Downloads_a_new_version_and_only_then_asks()
    {
        await _session.CheckIfDueAsync();

        Assert.Equal((UpdateStep.Ready, new Version(0, 3, 0)), (_session.Step, _session.Version));
        Assert.Equal(_server.Content, File.ReadAllBytes(FilePath));
        Assert.Equal("Dashy", _server.UserAgent);

        // It waits for the user, without a way around.
        _session.Postpone();
        Assert.Equal(UpdateStep.Ready, _session.Step);
    }

    [Fact]
    public async Task Says_nothing_when_there_is_nothing_new()
    {
        _server.Tag = "v0.2.0";
        await _session.CheckIfDueAsync();
        await _session.CheckIfDueAsync();
        Assert.Equal((UpdateStep.None, 1), (_session.Step, _server.Lists));

        _server.Tag = "v0.3.0";
        _time.Advance(UpdateSession.CheckEvery);
        await _session.CheckIfDueAsync();
        Assert.Equal(UpdateStep.Ready, _session.Step);
    }

    [Fact]
    public async Task Tries_again_later_without_a_connection()
    {
        _server.IsDown = true;
        await _session.CheckIfDueAsync();
        Assert.Equal(UpdateStep.None, _session.Step);

        _server.IsDown = false;
        _time.Advance(UpdateSession.RetryAfter);
        await _session.CheckIfDueAsync();
        Assert.Equal(UpdateStep.Ready, _session.Step);
    }

    [Theory]
    [InlineData("Another file!")]
    [InlineData("A much larger file than the one that was published.")]
    [InlineData("Short")]
    public async Task Never_offers_a_file_that_is_not_the_published_one(string sent)
    {
        _server.Sent = Encoding.UTF8.GetBytes(sent);

        await _session.CheckIfDueAsync();

        Assert.Equal(UpdateStep.None, _session.Step);
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public async Task Installs_and_asks_to_close()
    {
        await _session.CheckIfDueAsync();
        await _session.InstallAsync();

        Assert.Equal((UpdateStep.Installing, 1), (_session.Step, _closings));
        Assert.Equal(FilePath, _installer.Installed);

        // The new version cleans up.
        using var next = Open(new Version(0, 3, 0, 0));
        Assert.False(Directory.Exists(Updates));
    }

    [Fact]
    public async Task Never_installs_a_file_that_was_changed()
    {
        await _session.CheckIfDueAsync();
        await File.WriteAllTextAsync(FilePath, "Another file!", TestContext.Current.CancellationToken);
        await _session.InstallAsync();

        Assert.Equal((UpdateStep.Failed, 0), (_session.Step, _closings));
        Assert.Null(_installer.Installed);
    }

    [Fact]
    public async Task After_a_failure_the_user_can_try_again_or_go_on()
    {
        _installer.Works = false;
        await _session.CheckIfDueAsync();
        await _session.InstallAsync();
        Assert.Equal((UpdateStep.Failed, 0), (_session.Step, _closings));

        _session.Postpone();
        await _session.CheckIfDueAsync();
        Assert.Equal(UpdateStep.None, _session.Step);

        _time.Advance(UpdateSession.CheckEvery);
        await _session.CheckIfDueAsync();
        _installer.Works = true;
        await _session.InstallAsync();
        Assert.Equal(1, _closings);
    }

    [Fact]
    public async Task Opening_again_with_the_old_version_is_a_failure()
    {
        await _session.CheckIfDueAsync();
        await _session.InstallAsync();

        using var again = Open(new Version(0, 2, 0, 0));
        await again.CheckIfDueAsync();

        Assert.Equal(UpdateStep.Failed, again.Step);
    }

    [Fact]
    public void Only_updates_an_installed_copy()
    {
        var programs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs");

        Assert.True(SetupInstaller.IsSetupFolder(Path.Combine(programs, "Dashy") + Path.DirectorySeparatorChar));
        Assert.False(SetupInstaller.IsSetupFolder(_folder));
        Assert.False(SetupInstaller.IsInstalled);
    }

    private UpdateSession Open(Version current)
    {
        var session = new UpdateSession(_downloader, _installer, current, Updates, _time, new ErrorLog(Path.Combine(_folder, "dashy.log")));
        session.ClosingNeeded += (_, _) => _closings++;
        return session;
    }

    private sealed class FakeTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan time) => _now += time;
    }

    private sealed class FakeInstaller : IUpdateInstaller
    {
        public string FileName => "Dashy-Windows-Setup.exe";

        public bool Works { get; set; } = true;

        public string? Installed { get; private set; }

        public Task<bool> InstallAsync(string file)
        {
            Installed = file;
            return Task.FromResult(Works);
        }
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public byte[] Content { get; } = Encoding.UTF8.GetBytes("The new Dashy");

        public byte[]? Sent { get; set; }

        public string Tag { get; set; } = "v0.3.0";

        public bool IsDown { get; set; }

        public int Lists { get; private set; }

        public string? UserAgent { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (IsDown)
            {
                throw new HttpRequestException("No connection.");
            }

            UserAgent = request.Headers.UserAgent.ToString();
            var file = $"https://github.com/{ReleaseFeed.Repository}/releases/download/{Tag}/Dashy-Windows-Setup.exe";
            if (request.RequestUri == ReleaseFeed.Address)
            {
                Lists++;
                var asset = new
                {
                    name = "Dashy-Windows-Setup.exe",
                    size = Content.Length,
                    digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Content)),
                    browser_download_url = file,
                };
                return Reply(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new[] { new { tag_name = Tag, draft = false, assets = new[] { asset } } })));
            }

            Assert.Equal(file, request.RequestUri!.AbsoluteUri);
            return Reply(Sent ?? Content);
        }

        private static Task<HttpResponseMessage> Reply(byte[] content) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });
    }
}
