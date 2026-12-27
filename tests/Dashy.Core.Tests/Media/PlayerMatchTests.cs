using Dashy.Core.Media;

namespace Dashy.Core.Tests.Media;

public class PlayerMatchTests
{
    [Theory]
    [InlineData("msedgewebview2.exe", "msedgewebview2", null, true)]
    [InlineData("Spotify.exe", "spotify", null, true)]
    [InlineData("Chrome", "chrome", null, true)]
    [InlineData("Chrome.UserData.Profile1", "chrome", null, true)]
    [InlineData("SpotifyAB.SpotifyMusic_zpd!Spotify", "Spotify", "SpotifyAB.SpotifyMusic_zpd!Spotify", true)]
    [InlineData("SpotifyAB.SpotifyMusic_zpd!Spotify", "Spotify", null, false)]
    [InlineData("308046B0AF4A39CB", "firefox", null, false)]
    [InlineData("Spotify.exe", "chrome", null, false)]
    [InlineData("", "", null, false)]
    public void Knows_the_sound_of_a_player(string source, string process, string? appId, bool expected) =>
        Assert.Equal(expected, PlayerMatch.IsSame(source, process, appId));
}
