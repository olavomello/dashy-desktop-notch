namespace Dashy.Core.Platform;

public interface IMonitorService
{
    IReadOnlyList<MonitorInfo> Monitors { get; }

    /// <summary>Raised when monitors, resolution or scaling change. May arrive on any thread.</summary>
    event EventHandler? Changed;
}
