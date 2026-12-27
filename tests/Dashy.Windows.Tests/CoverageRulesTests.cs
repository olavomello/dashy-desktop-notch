using Dashy.Core.Platform;
using Dashy.Windows.AppWindows;
using static Dashy.Windows.Tests.Samples;

namespace Dashy.Windows.Tests;

public class CoverageRulesTests
{
    private static WindowCoverage OnLeft(params TopLevelWindow[] windows) =>
        CoverageRules.Resolve([Left, Right], windows)["left"];

    private static WindowCoverage OnRight(params TopLevelWindow[] windows) =>
        CoverageRules.Resolve([Left, Right], windows)["right"];

    [Fact]
    public void No_window_means_no_coverage() => Assert.Equal(WindowCoverage.None, OnLeft());

    [Fact]
    public void A_normal_window_does_not_cover() =>
        Assert.Equal(WindowCoverage.None, OnLeft(Window(new(100, 100, 800, 600))));

    [Fact]
    public void A_window_filling_only_the_work_area_does_not_cover() =>
        Assert.Equal(WindowCoverage.None, OnLeft(Window(WorkArea)));

    [Fact]
    public void A_maximized_window_covers_only_its_monitor()
    {
        var window = Window(new(-8, -8, 1936, 1048), maximized: true);

        Assert.Equal(WindowCoverage.Maximized, OnLeft(window));
        Assert.Equal(WindowCoverage.None, OnRight(window));
    }

    [Fact]
    public void A_maximized_window_without_a_taskbar_is_not_fullscreen() =>
        Assert.Equal(WindowCoverage.Maximized, OnRight(Window(Right.Bounds, maximized: true)));

    [Fact]
    public void A_borderless_window_over_the_whole_monitor_is_fullscreen() =>
        Assert.Equal(WindowCoverage.Fullscreen, OnLeft(Window(FullArea, caption: false)));

    [Fact]
    public void A_maximized_window_that_dropped_its_caption_is_fullscreen() =>
        Assert.Equal(WindowCoverage.Fullscreen, OnLeft(Window(FullArea, maximized: true, caption: false)));

    [Fact]
    public void A_captionless_maximized_window_beside_the_taskbar_is_maximized() =>
        Assert.Equal(WindowCoverage.Maximized, OnLeft(Window(WorkArea, maximized: true, caption: false)));

    [Fact]
    public void A_fullscreen_window_across_monitors_covers_each_one()
    {
        var window = Window(new(0, 0, 4480, 1440), caption: false);

        Assert.Equal(WindowCoverage.Fullscreen, OnLeft(window));
        Assert.Equal(WindowCoverage.Fullscreen, OnRight(window));
    }

    [Fact]
    public void A_smaller_window_on_top_does_not_change_the_coverage() =>
        Assert.Equal(
            WindowCoverage.Maximized,
            OnLeft(Window(new(100, 100, 800, 600)), Window(WorkArea, maximized: true)));

    [Fact]
    public void The_highest_covering_window_decides()
    {
        var maximized = Window(WorkArea, maximized: true);
        var fullscreen = Window(FullArea, caption: false);

        Assert.Equal(WindowCoverage.Maximized, OnLeft(maximized, fullscreen));
        Assert.Equal(WindowCoverage.Fullscreen, OnLeft(fullscreen, maximized));
    }

    [Theory]
    [InlineData(true, WindowCoverage.None)]
    [InlineData(false, WindowCoverage.Maximized)]
    public void Two_snapped_windows_hide_what_is_behind_unless_see_through(bool hides, WindowCoverage expected) =>
        Assert.Equal(
            expected,
            OnLeft(
                Window(new(0, 0, 960, 1032)),
                Window(new(960, 0, 960, 1032), hides: hides),
                Window(WorkArea, maximized: true)));

    [Fact]
    public void A_fullscreen_window_hidden_except_behind_the_taskbar_does_not_count() =>
        Assert.Equal(WindowCoverage.None, OnLeft(Window(WorkArea), Window(FullArea, caption: false)));

    [Fact]
    public void A_missing_monitor_equals_one_without_coverage()
    {
        var empty = new Dictionary<string, WindowCoverage>();

        Assert.True(CoverageRules.AreEqual(empty, new Dictionary<string, WindowCoverage> { ["a"] = WindowCoverage.None }));
        Assert.False(CoverageRules.AreEqual(empty, new Dictionary<string, WindowCoverage> { ["a"] = WindowCoverage.Maximized }));
    }
}
