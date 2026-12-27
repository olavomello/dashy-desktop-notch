using Dashy.Core.Notch;
using Dashy.Core.Platform;

namespace Dashy.Core.Tests.Notch;

public class NotchPlacementTests
{
    private static readonly ScreenRect Second = new(-1920, 100, 1920, 1080);

    private static MonitorInfo Monitor(string id, bool primary) => new(id, id, primary, Second, Second, 1);

    [Theory]
    [InlineData("b", "b")]
    [InlineData("unplugged", "a")]
    [InlineData(null, "a")]
    public void Chooses_the_preferred_monitor_or_the_primary(string? preferred, string expected)
    {
        MonitorInfo[] monitors = [Monitor("b", false), Monitor("a", true)];

        Assert.Equal(expected, NotchPlacement.ChooseMonitor(monitors, preferred)?.Id);
    }

    [Fact]
    public void Survives_having_no_monitor() => Assert.Null(NotchPlacement.ChooseMonitor([], "a"));

    [Theory]
    [InlineData(0.5, -1160)]
    [InlineData(0, -1920)]
    [InlineData(1, -400)]
    public void Stays_on_the_top_edge_of_its_monitor(double position, int expectedLeft) =>
        Assert.Equal(new ScreenRect(expectedLeft, 100, 400, 40), NotchPlacement.Place(Second, 400, 40, position));

    [Fact]
    public void Starts_at_the_left_edge_when_wider_than_the_monitor() =>
        Assert.Equal(-1920, NotchPlacement.Place(Second, 3000, 40, 0.5).X);

    [Theory]
    [InlineData(0.5, 240)]
    [InlineData(0, 0)]
    [InlineData(1, 480)]
    [InlineData(0.1, 120)]
    public void A_small_notch_reaches_the_corners_inside_its_window(double position, double expected) =>
        Assert.Equal(expected, NotchPlacement.OffsetInWindow(1920, 624, 144, position), 6);

    [Theory]
    [InlineData(0.5, 192, 0.6)]
    [InlineData(0.5, 5000, 0.9625)]
    [InlineData(0.5, -5000, 0.0375)]
    [InlineData(0.4, 185, 0.5)]
    [InlineData(0.5, 11, 0.5)]
    public void Dragging_stays_on_the_monitor_and_settles_in_the_middle(double start, double distance, double expected) =>
        Assert.Equal(expected, NotchPlacement.Drag(1920, 144, start, distance), 6);
}
