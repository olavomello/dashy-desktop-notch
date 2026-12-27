using Dashy.Core.Media;

namespace Dashy.Core.Tests.Media;

public class MediaSnapshotTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly MediaSnapshot Playing = new()
    {
        IsPlaying = true,
        Position = TimeSpan.FromSeconds(10),
        Duration = TimeSpan.FromSeconds(60),
        MeasuredAt = Start,
    };

    [Theory]
    [InlineData(5, 1, 15)]
    [InlineData(5, 2, 20)]
    [InlineData(500, 1, 60)]
    [InlineData(-5, 1, 10)]
    public void Moves_on_while_playing(int seconds, double rate, int expected) =>
        Assert.Equal(TimeSpan.FromSeconds(expected), (Playing with { Rate = rate }).PositionAt(Start.AddSeconds(seconds)));

    [Fact]
    public void Stands_still_while_paused() =>
        Assert.Equal(TimeSpan.FromSeconds(10), (Playing with { IsPlaying = false }).PositionAt(Start.AddSeconds(30)));

    [Fact]
    public void Is_zero_when_the_duration_is_unknown() =>
        Assert.Equal(TimeSpan.Zero, (Playing with { Duration = TimeSpan.Zero }).PositionAt(Start.AddSeconds(30)));
}
