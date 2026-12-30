using Dashy.Core.Prompter;

namespace Dashy.Core.Tests.Prompter;

public class PrompterSettingsTests
{
    [Fact]
    public void Values_out_of_range_are_brought_back()
    {
        var low = new PrompterSettings { Pace = 0, TextSize = 1, Lines = -3, Countdown = -1 }.Sanitize();
        var high = new PrompterSettings { Pace = 9999, TextSize = 500, Lines = 90, Countdown = 60 }.Sanitize();

        Assert.Equal((60, 16, 2, 0), (low.Pace, low.TextSize, low.Lines, low.Countdown));
        Assert.Equal((300, 40, 6, 10), (high.Pace, high.TextSize, high.Lines, high.Countdown));
    }
}
