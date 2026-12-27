using Dashy.App.Modules;

namespace Dashy.App.Tests.Modules;

public class FocusTextTests
{
    [Theory]
    [InlineData(1500, "25:00")]
    [InlineData(59.2, "1:00")]
    [InlineData(0.1, "0:01")]
    [InlineData(0, "0:00")]
    public void Reaches_zero_only_at_the_end(double seconds, string expected) =>
        Assert.Equal(expected, FocusText.Remaining(TimeSpan.FromSeconds(seconds)));
}
