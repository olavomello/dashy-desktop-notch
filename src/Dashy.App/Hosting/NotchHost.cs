using System.Windows;
using System.Windows.Threading;
using Dashy.App.Agents;
using Dashy.App.Modules;
using Dashy.App.Panel;
using Dashy.App.Prompter;
using Dashy.App.Shell;
using Dashy.Core.Notch;
using Dashy.Core.Platform;
using Dashy.Core.Prompter;
using Dashy.Core.Settings;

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
    private readonly IReadOnlyList<INotchModule> _modules;
    private readonly FileDropTarget _drops;
    private INotchModule? _active;
    private NotchState _shown;
    private bool _hasGreeted;
    private UIElement? _cover;
    private bool _isCovered;
    private string? _monitorId;

    public NotchHost(
        IMonitorService monitors,
        IWindowCoverageService coverage,
        IGlobalShortcutService shortcuts,
        SettingsSession session,
        IReadOnlyList<INotchModule> modules)
    {
        (_monitors, _coverage, _shortcuts, _session, _modules) = (monitors, coverage, shortcuts, session, modules);
        _clock = new MinuteClock(_window.ShowTime);
        _window.PointerEntered += (_, _) => _controller.PointerEntered();
        _window.PointerLeft += (_, _) => _controller.PointerLeft();
        _window.DragStarted += (_, _) => _controller.DragStarted();
        _window.Moved += (_, position) => MoveTo(position);
        _window.TypingChanged += (_, isTyping) =>
        {
            _controller.SetEditing(isTyping);
            ApplyCover();
        };
        _drops = new FileDropTarget(_window.DropArea);
        _drops.DragChanged += (_, isOver) => _controller.SetReceivingFile(isOver && !_isCovered);
        _drops.Dropped += OnFilesDropped;
        _controller.StateChanged += (_, _) => ShowState();
        _monitors.Changed += OnPlacementChanged;
        _session.Changed += OnPlacementChanged;
        _coverage.Changed += OnCoverageChanged;
        _shortcuts.Pressed += OnShortcutPressed;

        foreach (var module in _modules)
        {
            _window.Modules.Add(module);
            module.Changed += OnModuleChanged;
            module.Reacted += OnReacted;
            module.Called += OnCalled;
            module.Finished += OnModuleFinished;
        }

        UpdateActivity();
        ShowMood();
        Place();
        _window.ShowState(_controller.State);
    }

    /// <summary>Raised with a message when the new position could not be saved.</summary>
    public event EventHandler<string>? ProblemFound;

    public void Center() => MoveTo(AppSettings.CenterPosition);

    /// <summary>Opens the notch with only this in it, once the user stops typing. Null brings everything back.</summary>
    public void Cover(UIElement? view)
    {
        _cover = view;
        ApplyCover();
    }

    /// <summary>Opens the notch by itself, for something that waits for the user.</summary>
    public void Call() => _controller.SetAlert(true);

    public void Dispose()
    {
        _monitors.Changed -= OnPlacementChanged;
        _session.Changed -= OnPlacementChanged;
        _coverage.Changed -= OnCoverageChanged;
        _shortcuts.Pressed -= OnShortcutPressed;
        foreach (var module in _modules)
        {
            module.Changed -= OnModuleChanged;
            module.Reacted -= OnReacted;
            module.Called -= OnCalled;
            module.Finished -= OnModuleFinished;
        }

        _clock.Dispose();
        _controller.Dispose();
        _window.Close();
    }

    private void ApplyCover()
    {
        if (_isCovered == _cover is not null || (_cover is not null && (_controller.IsEditing || _controller.IsPresenting)))
        {
            return;
        }

        _isCovered = _cover is not null;
        _window.Modules.Cover(_cover);
        ShowMood();
        UpdateCoverage();
        _controller.SetAlert(_isCovered);
    }

    private void OnPlacementChanged(object? sender, EventArgs e) => _dispatcher.BeginInvoke(Place);

    private void OnCoverageChanged(object? sender, EventArgs e) => _dispatcher.BeginInvoke(UpdateCoverage);

    private void OnShortcutPressed(object? sender, EventArgs e) => _dispatcher.BeginInvoke(OnShortcut);

    private void OnShortcut()
    {
        if (_modules.FirstOrDefault(m => m.Stage is not null) is { } presenting)
        {
            presenting.PressShortcut();
            return;
        }

        _controller.ToggleByShortcut();
    }

    private void MoveTo(double position)
    {
        if (_monitorId is { } id && _session.MoveNotch(id, position) is { } problem)
        {
            ProblemFound?.Invoke(this, problem);
        }
    }

    private void OnModuleChanged(object? sender, EventArgs e)
    {
        _window.Modules.Refresh();
        ShowStage();
        UpdateActivity();
        ShowMood();
    }

    private void ShowStage()
    {
        var stage = _modules.FirstOrDefault(m => m.Stage is not null)?.Stage;
        _window.SetStage(stage);
        if (_controller.IsPresenting == stage is null)
        {
            _controller.SetPresenting(stage is not null);
            UpdateCoverage();
            ApplyCover();
        }
    }

    private void OnReacted(object? sender, MascotMood mood) => _window.Modules.React(mood);

    private void OnCalled(object? sender, EventArgs e)
    {
        if (_isCovered)
        {
            return;
        }

        if (sender is PrompterModule)
        {
            // Opening shows what is going on, such as the music, so its card is chosen afterwards.
            _controller.FileDropped();
            _window.Modules.Select(ModuleKind.Prompter);
            return;
        }

        // Never under the user's typing.
        if (!_controller.IsEditing)
        {
            _window.Modules.Select(((INotchModule)sender!).Kind);
        }

        _controller.SetAlert(true);
    }

    private void OnModuleFinished(object? sender, EventArgs e) => _window.EndTyping();

    private void ShowMood() => _window.Modules.ShowMood(_shown == NotchState.Receiving ? MascotMood.Listening : null);

    private void OnFilesDropped(object? sender, IReadOnlyList<string> paths)
    {
        if (_isCovered)
        {
            return;
        }

        _controller.FileDropped();
        if (_window.Modules.Shown == ModuleKind.Prompter && paths is [var script] && ScriptFile.CanRead(script)
            && _modules.OfType<PrompterModule>().FirstOrDefault() is { } prompter)
        {
            _ = prompter.OpenAsync(script);
            return;
        }

        _window.Modules.Select(ModuleKind.Shelf);
        _modules.OfType<ShelfModule>().FirstOrDefault()?.Add(paths);
    }

    private void ShowState()
    {
        if (_controller.State == NotchState.Receiving)
        {
            // The teleprompter takes files too, when it is the one in view.
            if (_shown != NotchState.Open || _window.Modules.Shown != ModuleKind.Prompter)
            {
                _window.Modules.Select(ModuleKind.Shelf);
            }
        }
        else if (_controller.State == NotchState.Open && _shown != NotchState.Receiving && _active is { } active)
        {
            _window.Modules.Select(active.Kind);
        }

        GreetOnOpening();
        _shown = _controller.State;
        ShowMood();
        _window.ShowState(_controller.State);
    }

    private void GreetOnOpening()
    {
        if (_controller.State == NotchState.Open && !_hasGreeted)
        {
            _hasGreeted = true;
            _window.Modules.React(MascotMood.Ready);
        }
    }

    private void UpdateActivity()
    {
        var kind = ActivityResolver.Resolve(IsActive(ModuleKind.Agents), IsActive(ModuleKind.Calendar), IsActive(ModuleKind.Focus), IsActive(ModuleKind.Music));
        var active = _modules.FirstOrDefault(m => m.Kind == kind);
        if (active != _active)
        {
            _active = active;
            if (active is not null)
            {
                _window.SetActivity(active.ActivityView, active.ActivityHidesClock);
            }
        }

        _controller.SetActivity(active is not null);
        if (kind != ModuleKind.Agents && !_isCovered)
        {
            _controller.SetAlert(false);
        }

        bool IsActive(ModuleKind candidate) => _modules.Any(m => m.Kind == candidate && m.HasActivity);
    }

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
            var coverage = _coverage.GetCoverage(id);
            _controller.SetCoverage(coverage);
            _modules.OfType<AgentsModule>().FirstOrDefault()?.SetReachable(coverage != WindowCoverage.Fullscreen && !_isCovered && !_controller.IsPresenting);
        }
    }
}
