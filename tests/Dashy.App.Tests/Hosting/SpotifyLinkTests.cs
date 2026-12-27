using System.IO;
using Dashy.App.Hosting;

namespace Dashy.App.Tests.Hosting;

public sealed class SpotifyLinkTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly List<Uri> _opened = [];

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Opens_the_installed_app()
    {
        Assert.True(await Link(_ => Task.FromResult(true)).OpenAsync());
        Assert.Equal([SpotifyLink.App], _opened);
    }

    [Fact]
    public async Task Opens_the_web_player_without_the_app()
    {
        Assert.True(await Link(_ => Task.FromResult(false)).OpenAsync());
        Assert.Equal([SpotifyLink.Web], _opened);
    }

    [Fact]
    public async Task Opens_the_web_player_when_the_app_does_not_open()
    {
        Assert.True(await Link(_ => Task.FromResult(true), link => link == SpotifyLink.Web).OpenAsync());
        Assert.Equal([SpotifyLink.App, SpotifyLink.Web], _opened);
    }

    [Fact]
    public async Task Opens_the_web_player_when_windows_cannot_tell()
    {
        Assert.True(await Link(_ => throw new InvalidOperationException()).OpenAsync());
        Assert.Equal([SpotifyLink.Web], _opened);
    }

    [Fact]
    public async Task Tells_when_nothing_opened() =>
        Assert.False(await Link(_ => Task.FromResult(false), _ => false).OpenAsync());

    private SpotifyLink Link(Func<Uri, Task<bool>> hasApp, Func<Uri, bool>? works = null) => new(
        hasApp,
        link =>
        {
            _opened.Add(link);
            return works?.Invoke(link) ?? true;
        },
        new ErrorLog(Path.Combine(_folder, "dashy.log")));
}
