using Dashy.Core.Platform;
using Dashy.Windows.AppWindows;
using Dashy.Windows.Interop;

namespace Dashy.Windows;

/// <summary>
/// Follows how much other apps cover each monitor, driven by system events only. Create and dispose it on a thread
/// that pumps messages, which is also where <see cref="Changed"/> is raised.
/// </summary>
public sealed class WindowCoverageService : IWindowCoverageService, IDisposable
{
    private const uint TimerMessage = 0x0113;
    private const uint MonitorsChangedMessage = 0x8000;
    private const nuint TimerId = 1;
    private const uint CoalesceMilliseconds = 100;

    private readonly IMonitorService _monitors;
    private readonly Func<IReadOnlyList<TopLevelWindow>> _readWindows;
    private readonly HiddenWindow _window;
    private readonly WindowEventHooks _hooks;
    private volatile IReadOnlyDictionary<string, WindowCoverage> _coverage = new Dictionary<string, WindowCoverage>();
    private HashSet<nint> _knownWindows = [];
    private bool _isUpdateScheduled;

    public WindowCoverageService(IMonitorService monitors)
        : this(monitors, WindowReader.Read)
    {
    }

    internal WindowCoverageService(IMonitorService monitors, Func<IReadOnlyList<TopLevelWindow>> readWindows)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        _monitors = monitors;
        _readWindows = readWindows;
        _window = new HiddenWindow(OnMessage);
        try
        {
            _hooks = new WindowEventHooks(OnWindowEvent);
        }
        catch
        {
            _window.Dispose();
            throw;
        }

        _coverage = ReadCoverage();
        _monitors.Changed += OnMonitorsChanged;
    }

    public event EventHandler? Changed;

    public WindowCoverage GetCoverage(string monitorId) => _coverage.GetValueOrDefault(monitorId);

    public void Dispose()
    {
        _monitors.Changed -= OnMonitorsChanged;
        _hooks.Dispose();
        _window.Dispose(); // Also ends its timer.
    }

    // May arrive on any thread, so it goes through the window's queue.
    private void OnMonitorsChanged(object? sender, EventArgs e) =>
        _ = NativeMethods.PostMessageW(_window.Handle, MonitorsChangedMessage, 0, 0);

    private void OnWindowEvent(nint window)
    {
        // Overlays that move all the time must not cost anything. A known window always counts, because after it
        // closes or hides it no longer looks relevant.
        if (_knownWindows.Contains(window) || WindowReader.MayBeRelevant(window))
        {
            ScheduleUpdate();
        }
    }

    private void OnMessage(uint message, nint wParam, nint lParam)
    {
        if (message == MonitorsChangedMessage)
        {
            ScheduleUpdate();
        }
        else if (message == TimerMessage && (nuint)wParam == TimerId)
        {
            _ = NativeMethods.KillTimer(_window.Handle, TimerId);
            _isUpdateScheduled = false;
            Update();
        }
    }

    /// <summary>The first event of a burst starts the wait, so a long drag still updates while it happens.</summary>
    private void ScheduleUpdate()
    {
        if (!_isUpdateScheduled)
        {
            _isUpdateScheduled = NativeMethods.SetTimer(_window.Handle, TimerId, CoalesceMilliseconds, 0) != 0;
        }
    }

    private void Update()
    {
        var current = ReadCoverage();
        var hasChanged = !CoverageRules.AreEqual(current, _coverage);
        _coverage = current;
        if (hasChanged)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private IReadOnlyDictionary<string, WindowCoverage> ReadCoverage()
    {
        var windows = _readWindows();
        _knownWindows = [.. windows.Select(window => window.Handle)];
        return CoverageRules.Resolve(_monitors.Monitors, windows);
    }
}
