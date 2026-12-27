using Dashy.Core.Platform;
using Dashy.Windows.AppWindows;
using static Dashy.Windows.Tests.Samples;

namespace Dashy.Windows.Tests;

public class WindowCoverageServiceTests
{
    [Fact]
    public void Reads_the_real_windows_and_reports_none_for_an_unknown_monitor()
    {
        using var monitors = new MonitorService();
        using var service = new WindowCoverageService(monitors);

        Assert.Equal(WindowCoverage.None, service.GetCoverage("unplugged"));
        Assert.All(monitors.Monitors, monitor => Assert.True(Enum.IsDefined(service.GetCoverage(monitor.Id))));
    }

    [Fact]
    public void A_burst_raises_one_event_and_only_when_the_coverage_changed()
    {
        IReadOnlyList<TopLevelWindow> windows = [];
        var monitors = new FakeMonitorService();
        using var service = new WindowCoverageService(monitors, () => windows);
        var raised = 0;
        service.Changed += (_, _) => raised++;

        monitors.RaiseChanged();
        MessagePump.RunFor(300);
        Assert.Equal(0, raised);

        windows = [Window(WorkArea, maximized: true)];
        monitors.RaiseChanged();
        monitors.RaiseChanged();
        Assert.True(MessagePump.RunUntil(() => raised > 0));
        MessagePump.RunFor(300);

        Assert.Equal(1, raised);
        Assert.Equal(WindowCoverage.Maximized, service.GetCoverage("left"));
    }

    [Fact]
    public void An_unplugged_monitor_stops_being_covered()
    {
        var monitors = new FakeMonitorService { Monitors = [Left, Right] };
        using var service = new WindowCoverageService(monitors, () => [Window(Right.Bounds, maximized: true)]);
        Assert.Equal(WindowCoverage.Maximized, service.GetCoverage("right"));
        var raised = 0;
        service.Changed += (_, _) => raised++;

        monitors.Monitors = [Left];
        monitors.RaiseChanged();

        Assert.True(MessagePump.RunUntil(() => raised == 1));
        Assert.Equal(WindowCoverage.None, service.GetCoverage("right"));
    }

    [Fact]
    public void Disposing_twice_is_safe_and_stops_listening()
    {
        var monitors = new FakeMonitorService();
        var service = new WindowCoverageService(monitors, () => []);

        service.Dispose();
        service.Dispose();

        Assert.False(monitors.HasSubscribers);
    }
}
