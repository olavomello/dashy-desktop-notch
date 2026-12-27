namespace Dashy.Windows.Tests;

public sealed class AppLinksTests
{
    [Fact]
    public async Task Finds_the_app_that_opens_settings() => Assert.True(await AppLinks.HasAppAsync(new Uri("ms-settings:")));

    [Fact]
    public async Task Finds_no_app_for_an_unknown_link() => Assert.False(await AppLinks.HasAppAsync(new Uri("dashy-nobody-opens-this:")));
}
