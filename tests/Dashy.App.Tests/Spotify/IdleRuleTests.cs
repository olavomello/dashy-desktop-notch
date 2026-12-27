using Dashy.App.Spotify;

namespace Dashy.App.Tests.Spotify;

public sealed class IdleRuleTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    private readonly IdleRule _rule = new();

    [Fact]
    public void Ends_soon_when_closed_without_playing()
    {
        Assert.False(_rule.IsOver(isInUse: true, isPlaying: false, Start));
        Assert.False(_rule.IsOver(isInUse: false, isPlaying: false, Start.AddSeconds(1)));
        Assert.True(_rule.IsOver(isInUse: false, isPlaying: false, Start + IdleRule.ShortPatience));
    }

    [Fact]
    public void Goes_on_while_music_plays() =>
        Assert.False(_rule.IsOver(isInUse: false, isPlaying: true, Start.AddHours(5)));

    [Fact]
    public void Waits_after_a_pause()
    {
        _rule.IsOver(isInUse: false, isPlaying: true, Start);
        Assert.False(_rule.IsOver(isInUse: false, isPlaying: false, Start + IdleRule.Patience - TimeSpan.FromSeconds(1)));
        Assert.True(_rule.IsOver(isInUse: false, isPlaying: false, Start + IdleRule.Patience));
    }

    [Fact]
    public void Starts_waiting_again_after_each_use()
    {
        _rule.IsOver(isInUse: false, isPlaying: true, Start);
        _rule.IsOver(isInUse: true, isPlaying: false, Start.AddHours(1));
        Assert.False(_rule.IsOver(isInUse: false, isPlaying: false, Start.AddHours(1).AddMinutes(1)));
    }
}
