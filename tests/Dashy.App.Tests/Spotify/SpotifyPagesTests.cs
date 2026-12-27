using Dashy.App.Spotify;

namespace Dashy.App.Tests.Spotify;

public sealed class SpotifyPagesTests
{
    [Theory]
    [InlineData("https://open.spotify.com/playlist/1")]
    [InlineData("https://accounts.spotify.com/login")]
    [InlineData("https://spotify.com/")]
    [InlineData("https://accounts.google.com/o/oauth2/auth")]
    public void Allows_spotify_and_its_sign_in_pages(string page) => Assert.True(SpotifyPages.IsAllowed(new Uri(page)));

    [Theory]
    [InlineData("http://open.spotify.com/")]
    [InlineData("https://notspotify.com/")]
    [InlineData("https://spotify.com.example.org/")]
    [InlineData("https://open.spotify.com@example.org/")]
    [InlineData("https://www.google.com/")]
    [InlineData("file:///C:/Windows/win.ini")]
    [InlineData("spotify:track:1")]
    public void Refuses_everything_else(string page) => Assert.False(SpotifyPages.IsAllowed(new Uri(page)));
}
