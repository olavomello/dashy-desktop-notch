using Avalonia.Controls;
using Avalonia.Threading;
using Dashy.App.Hosting;
using Dashy.Core.Notch;
using Dashy.Core.Settings;
using Dashy.Desktop.Modules;
using Dashy.Desktop.Panel;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Hosting;

/// <summary>Connects the notch rules, the modules and the window. Used from the UI thread.</summary>
internal sealed class NotchHost : IDisposable
{
    private readonly NotchController _controller = new(TimeProvider.System);
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly NotchWindow _window;
    private readonly SettingsSession _session;
    private readonly IReadOnlyList<INotchModule> _modules;
    private INotchModule? _active;
    private NotchState _shown;
    private bool _hasGreeted;
    private Control? _cover;
    private bool _isCovered;
    private DateTime _time;
    private string? _monitorId;

    public NotchHost(NotchWindow window, SettingsSession session, IReadOnlyList<INotchModule> modules)
    {
        (_window, _session, _modules) = (window, session, modules);
        _window.PointerCame += (_, _) => _controller.PointerEntered();
        _window.PointerLeft += (_, _) => _controller.PointerLeft();
        _window.DragStarted += (_, _) => _controller.DragStarted();
        _window.Moved += (_, position) => MoveTo(position);
        _window.TypingChanged += (_, isTyping) =>
        {
            _controller.SetEditing(isTyping);
            ApplyCover();
        };
        var drops = new FileDrop(_window.DropArea);
        drops.DragChanged += (_, isOver) => _controller.SetReceivingFile(isOver && !_isCovered);
        drops.Dropped += OnFilesDropped;
        _controller.StateChanged += (_, _) => ShowState();
        _window.Screens.Changed += OnPlacementChanged;
        _session.Changed += OnPlacementChanged;

        foreach (var module in _modules)
        {
            _window.Modules.Add(module);
            module.Changed += OnModuleChanged;
            module.Reacted += OnReacted;
        }

        _clock.Tick += (_, _) => ShowTime(DateTime.Now);
        _clock.Start();
        ShowTime(DateTime.Now);
        UpdateActivity();
        ShowMood();
        _window.Show();
        Place();
        _window.ShowState(_controller.State);
    }

    public void Center() => MoveTo(AppSettings.CenterPosition);

    /// <summary>Opens the notch with only this in it, once the user stops typing. Null brings everything back.</summary>
    public void Cover(Control? view)
    {
        _cover = view;
        ApplyCover();
    }

    /// <summary>Opens the notch by itself, for something that waits for the user.</summary>
    public void Call() => _controller.SetAlert(true);

    public void Dispose()
    {
        _clock.Stop();
        _window.Screens.Changed -= OnPlacementChanged;
        _session.Changed -= OnPlacementChanged;
        foreach (var module in _modules)
        {
            module.Changed -= OnModuleChanged;
            module.Reacted -= OnReacted;
        }

        _controller.Dispose();
        _window.Close();
    }

    /// <summary>Reads the clock every second, which also notices sleep and changes to the time.</summary>
    private void ShowTime(DateTime now)
    {
        var minute = now.Date.AddMinutes((int)now.TimeOfDay.TotalMinutes);
        if (minute != _time)
        {
            _time = minute;
            _window.ShowTime(minute);
        }
    }

    private void ApplyCover()
    {
        if (_isCovered == _cover is not null || (_cover is not null && _controller.IsEditing))
        {
            return;
        }

        _isCovered = _cover is not null;
        _window.Modules.Cover(_cover);
        ShowMood();
        _controller.SetAlert(_isCovered);
    }

    private void OnPlacementChanged(object? sender, EventArgs e) => Place();

    private void MoveTo(double position)
    {
        if (_monitorId is { } id && _session.MoveNotch(id, position) is { } problem)
        {
            _window.Notify(problem);
        }
    }

    private void OnModuleChanged(object? sender, EventArgs e)
    {
        UpdateActivity();
        ShowMood();
    }

    private void OnReacted(object? sender, MascotMood mood) => _window.Modules.React(mood);

    private void ShowMood() => _window.Modules.ShowMood(_shown == NotchState.Receiving ? MascotMood.Listening : null);

    private void OnFilesDropped(object? sender, IReadOnlyList<string> paths)
    {
        if (_isCovered)
        {
            return;
        }

        _modules.OfType<ShelfModule>().Single().Add(paths);
        _controller.FileDropped();
    }

    private void ShowState()
    {
        if (_controller.State == NotchState.Receiving)
        {
            _window.Modules.Select(ModuleKind.Shelf);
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
        var kind = ActivityResolver.Resolve(isAgentAsking: false, IsActive(ModuleKind.Calendar), IsActive(ModuleKind.Focus), isMusicPlaying: false);
        var active = _modules.FirstOrDefault(m => m.Kind == kind);
        if (active != _active)
        {
            _active = active;
            _window.SetActivity(active?.Activity);
        }

        _controller.SetActivity(active is not null);

        bool IsActive(ModuleKind candidate) => _modules.Any(m => m.Kind == candidate && m.HasActivity);
    }

    private void Place()
    {
        // With no monitor, such as during a cable swap, wait for the next change.
        if (NotchPlacement.ChooseMonitor(Monitors.Of(_window), _session.Current.MonitorId) is { } monitor)
        {
            _monitorId = monitor.Id;
            _window.PlaceOn(monitor, _session.Current.GetPosition(monitor.Id));
        }
    }
}
