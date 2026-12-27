using Dashy.App.Shell;

namespace Dashy.App.Tests.Shell;

public class MinuteClockTests
{
    [Theory]
    [InlineData(0, 60_020)]
    [InlineData(59_500, 520)]
    public void Waits_until_just_after_the_next_minute(int millisecondsIntoMinute, int expected)
    {
        var now = new DateTime(2026, 1, 1, 10, 30, 0).AddMilliseconds(millisecondsIntoMinute);

        Assert.Equal(TimeSpan.FromMilliseconds(expected), MinuteClock.UntilNextMinute(now));
    }
}
