using Dashy.Core.Platform;

namespace Dashy.Windows.Tests;

public class ScreenGeometryTests
{
    private static readonly ScreenRect Area = new(-100, 50, 200, 100);

    [Theory]
    [InlineData(-100, 50, 200, 100, true)]
    [InlineData(-108, 42, 216, 116, true)]
    [InlineData(-99, 50, 200, 100, false)]
    [InlineData(-100, 51, 200, 100, false)]
    [InlineData(-100, 50, 199, 100, false)]
    [InlineData(-100, 50, 200, 99, false)]
    public void Contains_needs_every_edge(int x, int y, int width, int height, bool expected) =>
        Assert.Equal(expected, ScreenGeometry.Contains(new(x, y, width, height), Area));

    [Fact]
    public void Intersect_returns_the_shared_part() =>
        Assert.Equal(new ScreenRect(0, 60, 100, 90), ScreenGeometry.Intersect(Area, new(0, 60, 500, 500)));

    [Fact]
    public void Intersect_of_touching_rectangles_is_empty() =>
        Assert.Equal(default, ScreenGeometry.Intersect(Area, new(100, 50, 10, 10)));

    [Fact]
    public void Two_halves_hide_the_whole() =>
        Assert.False(ScreenGeometry.HasVisiblePart(Area, [new(-100, 50, 100, 100), new(0, 50, 100, 100)]));

    [Fact]
    public void A_gap_between_covers_stays_visible() =>
        Assert.True(ScreenGeometry.HasVisiblePart(Area, [new(-100, 50, 100, 100), new(5, 50, 95, 100)]));

    [Fact]
    public void A_rounding_gap_does_not_count() =>
        Assert.False(ScreenGeometry.HasVisiblePart(Area, [new(-100, 50, 100, 100), new(2, 50, 98, 100)]));

    [Fact]
    public void A_cover_in_the_middle_leaves_the_edges() =>
        Assert.True(ScreenGeometry.HasVisiblePart(Area, [new(-50, 70, 100, 50)]));

    [Fact]
    public void An_empty_area_is_never_visible() =>
        Assert.False(ScreenGeometry.HasVisiblePart(default, []));
}
