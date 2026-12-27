using Dashy.Windows.AppWindows;

namespace Dashy.Windows.Tests;

public class WindowFilterTests
{
    private static readonly WindowTraits App = new("Chrome_WidgetWin_1", 0x100, true, false, false, false, null);

    [Fact]
    public void An_app_window_is_relevant() => Assert.True(WindowFilter.IsRelevant(App));

    [Fact]
    public void A_partly_transparent_app_is_relevant() =>
        Assert.True(WindowFilter.IsRelevant(App with { ExtendedStyle = WindowFilter.LayeredStyle, Alpha = 200 }));

    [Theory]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    [InlineData("Shell_TrayWnd")]
    [InlineData("Shell_SecondaryTrayWnd")]
    [InlineData("Windows.UI.Core.CoreWindow")]
    [InlineData("XamlExplorerHostIslandWindow")]
    public void The_desktop_and_system_surfaces_are_ignored(string className) =>
        Assert.False(WindowFilter.IsRelevant(App with { ClassName = className }));

    [Theory]
    [InlineData(WindowFilter.TransparentStyle)]
    [InlineData(WindowFilter.ToolWindowStyle)]
    [InlineData(WindowFilter.NoActivateStyle)]
    public void Overlays_and_tool_windows_are_ignored(uint style) =>
        Assert.False(WindowFilter.IsRelevant(App with { ExtendedStyle = App.ExtendedStyle | style }));

    [Fact]
    public void Windows_the_user_cannot_see_are_ignored()
    {
        Assert.False(WindowFilter.IsRelevant(App with { IsVisible = false }));
        Assert.False(WindowFilter.IsRelevant(App with { IsMinimized = true }));
        Assert.False(WindowFilter.IsRelevant(App with { IsCloaked = true }));
        Assert.False(WindowFilter.IsRelevant(App with { Alpha = 0 }));
    }

    [Fact]
    public void This_app_is_ignored() => Assert.False(WindowFilter.IsRelevant(App with { IsOwnProcess = true }));
}
