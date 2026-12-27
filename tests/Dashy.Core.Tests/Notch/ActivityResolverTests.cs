using Dashy.Core.Notch;

namespace Dashy.Core.Tests.Notch;

public class ActivityResolverTests
{
    [Theory]
    [InlineData(true, true, true, ModuleKind.Calendar)]
    [InlineData(false, true, true, ModuleKind.Focus)]
    [InlineData(false, false, true, ModuleKind.Music)]
    [InlineData(false, false, false, null)]
    public void Shows_the_most_urgent_one(bool meeting, bool timer, bool music, ModuleKind? expected) =>
        Assert.Equal(expected, ActivityResolver.Resolve(meeting, timer, music));
}
