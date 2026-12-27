using Dashy.Core.Notch;
using Dashy.Core.Platform;

namespace Dashy.Core.Tests.Notch;

public class NotchStateResolverTests
{
    [Theory]
    // receiving, pointer, shortcut, coverage, activity, expected
    [InlineData(false, false, false, WindowCoverage.None, false, NotchState.Rest)]
    [InlineData(false, false, false, WindowCoverage.None, true, NotchState.Activity)]
    [InlineData(false, false, false, WindowCoverage.Maximized, true, NotchState.Collapsed)]
    [InlineData(false, true, false, WindowCoverage.Maximized, true, NotchState.Open)]
    [InlineData(false, false, true, WindowCoverage.Maximized, true, NotchState.Open)]
    [InlineData(true, true, true, WindowCoverage.Maximized, true, NotchState.Receiving)]
    [InlineData(true, false, false, WindowCoverage.None, true, NotchState.Receiving)]
    [InlineData(false, false, false, WindowCoverage.Fullscreen, true, NotchState.Hidden)]
    [InlineData(false, true, false, WindowCoverage.Fullscreen, false, NotchState.Hidden)]
    [InlineData(true, false, false, WindowCoverage.Fullscreen, false, NotchState.Hidden)]
    [InlineData(false, false, true, WindowCoverage.Fullscreen, false, NotchState.Open)]
    [InlineData(true, false, true, WindowCoverage.Fullscreen, false, NotchState.Receiving)]
    public void Follows_the_precedence(
        bool receiving, bool pointer, bool shortcut, WindowCoverage coverage, bool activity, NotchState expected)
    {
        var inputs = new NotchInputs
        {
            IsReceivingFile = receiving,
            IsOpenedByPointer = pointer,
            IsOpenedByShortcut = shortcut,
            Coverage = coverage,
            HasActivity = activity,
        };

        Assert.Equal(expected, NotchStateResolver.Resolve(inputs));
    }
}
