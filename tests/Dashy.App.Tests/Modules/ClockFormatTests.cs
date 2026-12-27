using Dashy.App.Modules;

namespace Dashy.App.Tests.Modules;

public class ClockFormatTests
{
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(65, "1:05")]
    [InlineData(1500, "25:00")]
    [InlineData(3725, "1:02:05")]
    public void Shows_hours_only_when_needed(int seconds, string expected) =>
        Assert.Equal(expected, ClockFormat.Format(TimeSpan.FromSeconds(seconds)));
}
