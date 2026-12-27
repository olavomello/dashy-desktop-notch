using System.Runtime.InteropServices;
using Dashy.Core.Platform;
using Dashy.Windows.Monitors;

namespace Dashy.Windows.Tests;

public class MonitorServiceTests
{
    [Fact]
    public void Lists_the_connected_monitors()
    {
        using var service = new MonitorService();

        Assert.NotEmpty(service.Monitors);
        Assert.Single(service.Monitors, monitor => monitor.IsPrimary);
        Assert.Equal(service.Monitors.Count, service.Monitors.Select(monitor => monitor.Id).Distinct().Count());
        Assert.All(service.Monitors, monitor =>
        {
            Assert.NotEmpty(monitor.Id);
            Assert.NotEmpty(monitor.Name);
            Assert.True(ScreenGeometry.Contains(monitor.Bounds, monitor.WorkArea));
            Assert.InRange(monitor.Scale, 1, 5);
        });
    }

    [Theory]
    [InlineData(MonitorService.DisplayChange)]
    [InlineData(MonitorService.SettingChange)]
    [InlineData(MonitorService.DpiChanged)]
    public void Raises_the_event_only_when_something_changed(uint message)
    {
        IReadOnlyList<MonitorInfo> connected = [Samples.Left, Samples.Right];
        using var service = new MonitorService(() => connected);
        var raised = 0;
        service.Changed += (_, _) => raised++;

        Send(service.WindowHandle, message);
        Assert.Equal(0, raised);

        connected = [Samples.Left with { Scale = 1.25 }];
        Send(service.WindowHandle, message);

        Assert.Equal(1, raised);
        Assert.Equal(connected, service.Monitors);
    }

    [Fact]
    public void Disposing_twice_is_safe()
    {
        var service = new MonitorService();
        service.Dispose();
        service.Dispose();
        Assert.Equal(0, service.WindowHandle);
    }

    [Fact]
    public void Names_are_filled_and_distinct() =>
        Assert.Equal(
            ["LG (1)", "Display 2", "LG (3)", "Dell"],
            MonitorNaming.MakeDistinct(["LG", null, " LG ", "Dell"]));

    /// <summary>These messages carry a pointer, so Windows only accepts them sent, never posted.</summary>
    private static void Send(nint window, uint message)
    {
        var emptyData = Marshal.StringToHGlobalUni(new string('\0', 16));
        _ = SendMessageW(window, message, 0, emptyData);
        Marshal.FreeHGlobal(emptyData);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint SendMessageW(nint window, uint message, nint wParam, nint lParam);
}
