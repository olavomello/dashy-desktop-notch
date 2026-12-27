using System.Windows.Threading;
using Dashy.App.Shell;
using Dashy.Core.Notch;
using Dashy.Core.Platform;

namespace Dashy.App.Hosting;

/// <summary>Connects system events, the notch rules and the window. Service events may arrive on any thread.</summary>
internal sealed class NotchHost : IDisposable
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly NotchController _controller = new(TimeProvider.System);
    private readonly NotchWindow _window = new();
    private readonly MinuteClock _clock;
    private readonly IMonitorService _monitors;
    private readonly IWindowCoverageService _coverage;
    private readonly IGlobalShortcutService _shortcuts;
    private readonly SettingsSession _session;
    private string? _monitorId;

    public NotchHost(
        IMonitorService monitors,
        IWindowCoverageService coverage,
        IGlobalShortcutService shortcuts,
        SettingsSession session)
    {
        (_monitors, _coverage, _shortcuts, _session) = (monitors, coverage, shortcuts, session);
        _clock = new MinuteClock(_window.ShowTime);
        _window.PointerEntered += (_, _) => _controller.PointerEntered();
        _window.PointerLeft += (_, _) => _controller.PointerLeft();
        _controller.StateChanged += (_, _) => _window.ShowState(_controller.State);
        _monitors.Changed += OnPlacementChanged;
        _session.Changed += OnPlacementChanged;
        _coverage.Changed += OnCoverageChanged;
        _shortcuts.Pressed += OnShortcutPressed;

        Place();
        _window.ShowState(_controller.State);
    }

    public void Dispose()
    {
        _monitors.Changed -= OnPlacementChanged;
        _session.Changed -= OnPlacementChanged;
        _coverage.Changed -= OnCoverageChanged;
        _shortcuts.Pressed -= OnShortcutPressed;
        _clock.Dispose();
        _controller.Dispose();
        _window.Close();
    }

    private void OnPlacementChanged(object? sender, EventArgs e) => _dispatcher.BeginInvoke(Place);

    private void OnCoverageChanged(object? sender, EventArgs e) => _dispatcher.BeginInvoke(UpdateCoverage);

    private void OnShortcutPressed(object? sender, EventArgs e) => _dispatcher.BeginInvoke(_controller.ToggleByShortcut);

    private void Place()
    {
        // With no monitor, such as during a cable swap, wait for the next change.
        if (NotchPlacement.ChooseMonitor(_monitors.Monitors, _session.Current.MonitorId) is not { } monitor)
        {
            return;
        }

        _monitorId = monitor.Id;
        _window.PlaceOn(monitor, _session.Current.GetPosition(monitor.Id));
        UpdateCoverage();
    }

    private void UpdateCoverage()
    {
        if (_monitorId is { } id)
        {
            _controller.SetCoverage(_coverage.GetCoverage(id));
        }
    }
}
