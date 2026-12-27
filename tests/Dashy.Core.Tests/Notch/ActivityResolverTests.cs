using Dashy.Core.Notch;

namespace Dashy.Core.Tests.Notch;

public class ActivityResolverTests
{
    [Theory]
    [InlineData(true, true, true, true, ModuleKind.Agents)]
    [InlineData(false, true, true, true, ModuleKind.Calendar)]
    [InlineData(false, false, true, true, ModuleKind.Focus)]
    [InlineData(false, false, false, true, ModuleKind.Music)]
    [InlineData(false, false, false, false, null)]
    public void Shows_the_most_urgent_one(bool agent, bool meeting, bool timer, bool music, ModuleKind? expected) =>
        Assert.Equal(expected, ActivityResolver.Resolve(agent, meeting, timer, music));
}
