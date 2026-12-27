using System.Windows.Threading;
using Microsoft.Win32;

namespace Dashy.App.Shell;

/// <summary>Ticks once at the start of each minute, and when the system clock jumps.</summary>
internal sealed class MinuteClock : IDisposable
{
    private readonly DispatcherTimer _timer = new();
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly Action<DateTime> _tick;

    public MinuteClock(Action<DateTime> tick)
    {
        _tick = tick;
        _timer.Tick += OnTimer;
        SystemEvents.TimeChanged += OnClockJump;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        Update();
    }

    /// <summary>Time left until just after the next minute starts, so rounding never shows the old one.</summary>
    internal static TimeSpan UntilNextMinute(DateTime now) =>
        TimeSpan.FromTicks(TimeSpan.TicksPerMinute - (now.Ticks % TimeSpan.TicksPerMinute)) + TimeSpan.FromMilliseconds(20);

    public void Dispose()
    {
        _timer.Stop();
        SystemEvents.TimeChanged -= OnClockJump;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
    }

    private void OnTimer(object? sender, EventArgs e) => Update();

    private void OnClockJump(object? sender, EventArgs e) => _dispatcher.BeginInvoke(Update);

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            _dispatcher.BeginInvoke(Update);
        }
    }

    private void Update()
    {
        var now = DateTime.Now;
        _timer.Interval = UntilNextMinute(now);
        _timer.Start();
        _tick(now);
    }
}
