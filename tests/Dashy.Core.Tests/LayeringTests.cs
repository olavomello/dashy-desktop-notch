using Dashy.Core.Platform;

namespace Dashy.Core.Tests;

public class LayeringTests
{
    [Fact]
    public void Core_does_not_reference_windows_or_wpf()
    {
        var references = typeof(IMonitorService).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        Assert.DoesNotContain(references, name =>
            name.StartsWith("Presentation", StringComparison.Ordinal)
            || name is "WindowsBase" or "Microsoft.Windows.SDK.NET" or "Dashy.Windows" or "Dashy");
    }
}
