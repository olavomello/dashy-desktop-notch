using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Platform;
using Avalonia.Threading;
using Dashy.Core.Notch;
using Dashy.Core.Platform;
using Dashy.Desktop.Panel;
using Dashy.Desktop.Sounds;

namespace Dashy.Desktop.Shell;

/// <summary>
/// The notch itself. The window has the size of the state, because on these systems a transparent area does not
/// always let clicks through. It grows before the shape inside it does, and shrinks after.
/// </summary>
internal sealed partial class NotchWindow : Window
{
    /// <summary>A shorter movement is still a click.</summary>
    private const double DragThreshold = 6;

    /// <summary>A little longer than the animation of the shape.</summary>
    private static readonly TimeSpan ShrinkAfter = TimeSpan.FromMilliseconds(360);

    private readonly DispatcherTimer _shrink = new() { Interval = ShrinkAfter };
    private NotchState _state = NotchState.Rest;
    private MonitorInfo? _monitor;
    private double _position;
    private Size _size = NotchLayout.SizeOf(NotchState.Rest);
    private DragSession? _drag;
    private NotchStage? _stage;

    public NotchWindow()
    {
        InitializeComponent();
        Icon = TrayMenu.AppIcon();
        (Width, Height) = (Body.Width, Body.Height) = (_size.Width, _size.Height);
        _shrink.Tick += (_, _) => FitWindow();
        Body.PointerEntered += (_, _) => PointerCame?.Invoke(this, EventArgs.Empty);
        Body.PointerExited += (_, _) => PointerLeft?.Invoke(this, EventArgs.Empty);
        Body.PointerPressed += OnBodyPressed;
        Body.PointerMoved += OnBodyMoved;
        Body.PointerReleased += (_, e) => e.Pointer.Capture(null);
        Body.PointerCaptureLost += (_, _) => EndDrag();
        Deactivated += (_, _) => FocusManager?.Focus(null);
        AddHandler(GotFocusEvent, (_, _) => UpdateTyping());
        AddHandler(LostFocusEvent, (_, _) => Dispatcher.UIThread.Post(UpdateTyping));
        KeyDown += OnKeyDown;
    }

    public PanelView Modules => PanelArea;

    /// <summary>Where files can be dropped.</summary>
    public Control DropArea => Body;

    public event EventHandler? PointerCame;

    public event EventHandler? PointerLeft;

    /// <summary>Raised with true when the user starts typing in the notch, and with false when it ends.</summary>
    public event EventHandler<bool>? TypingChanged;

    /// <summary>The user started to move the notch.</summary>
    public event EventHandler? DragStarted;

    /// <summary>The user moved the notch to this position, from 0 to 1.</summary>
    public event EventHandler<double>? Moved;

    private bool IsTyping { get; set; }

    public void SetMenu(IEnumerable<(string Text, Action Run)> actions)
    {
        var menu = new ContextMenu();
        foreach (var (text, run) in actions)
        {
            var item = new MenuItem { Header = text };
            item.Click += (_, _) => run();
            menu.Items.Add(item);
        }

        Body.ContextMenu = menu;
    }

    public void Notify(string problem) => PanelArea.Notify(problem);

    public void PlaceOn(MonitorInfo monitor, double position)
    {
        (_monitor, _position) = (monitor, position);
        Place(SizeOf(_state).Width);
    }

    public void ShowTime(DateTime now)
    {
        ClockText.Text = now.ToString("t", CultureInfo.CurrentCulture);
        PanelArea.ShowTime(now);
    }

    /// <summary>Chooses what the closed notch shows besides the clock.</summary>
    public void SetActivity(ActivityView? view)
    {
        ActivityArea.Content = view;
        ShowClosed();
    }

    /// <summary>What fills the notch while it is presenting. It may change size meanwhile.</summary>
    public void SetStage(NotchStage? stage)
    {
        _stage = stage;
        if (OperatingSystem.IsMacOS() && TryGetPlatformHandle() is IMacOSTopLevelPlatformHandle window)
        {
            MacInterop.SetPrivate(window.NSWindow, stage is { IsPrivate: true });
        }

        if (stage is not null)
        {
            // Of its own size, so the text does not move while the notch grows and shrinks around it.
            (StageArea.Content, StageArea.Width, StageArea.Height) = (stage.View, stage.Size.Width, stage.Size.Height);
            if (_state == NotchState.Presenting)
            {
                ShowState(_state);
            }
        }
    }

    public void ShowState(NotchState state)
    {
        _state = state;
        var size = SizeOf(state);
        var isOpen = NotchLayout.IsOpen(state);
        if (!isOpen)
        {
            FocusManager?.Focus(null);
        }

        _shrink.Stop();
        if (size.Width > _size.Width || size.Height > _size.Height)
        {
            Resize(size, Body.Bounds.Width);
        }
        else if (size != _size)
        {
            _shrink.Start();
        }

        (Body.Width, Body.Height, Body.Margin) = (size.Width, size.Height, MarginFor(size.Width));
        ShowClosed();
        Fade(PanelArea, isOpen);
        PanelArea.SetAwake(isOpen);
        Fade(StageArea, state == NotchState.Presenting);
    }

    private static void Fade(Control element, bool isVisible) => (element.Opacity, element.IsHitTestVisible) = (isVisible ? 1 : 0, isVisible);

    private Size SizeOf(NotchState state) => state == NotchState.Presenting && _stage is { } stage ? stage.Size : NotchLayout.SizeOf(state);

    private static double EdgeOf(MonitorInfo monitor) => monitor.WorkArea.Width / monitor.Scale;

    private void ShowClosed()
    {
        var view = _state == NotchState.Activity ? ActivityArea.Content as ActivityView : null;
        ActivityArea.Opacity = view is null ? 0 : 1;
        ClockText.HorizontalAlignment = view is null ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        ClockText.Opacity = !NotchLayout.IsClosed(_state) || view is { HidesClock: true } ? 0 : 1;
    }

    private void FitWindow()
    {
        _shrink.Stop();
        Resize(SizeOf(_state), SizeOf(_state).Width);
    }

    /// <param name="shape">Width of the shape at this moment.</param>
    private void Resize(Size size, double shape)
    {
        _size = size;
        (Width, Height) = (size.Width, size.Height);
        Place(shape);
    }

    /// <summary>Keeps the shape where it is on the screen while the window around it changes, so this part is not animated.</summary>
    private void Place(double shape)
    {
        if (_monitor is not { } monitor)
        {
            return;
        }

        Position = NotchLayout.PlaceOf(monitor, _size, _position);
        var transitions = Body.Transitions;
        Body.Transitions = null;
        Body.Margin = MarginFor(shape);
        Body.Transitions = transitions;
    }

    private Thickness MarginFor(double width) => _monitor is { } monitor
        ? new(NotchPlacement.OffsetInWindow(EdgeOf(monitor), _size.Width, width, _position), 0, 0, 0)
        : default;

    /// <summary>Buttons, text and shelf items handle the press themselves, so this is only for empty areas.</summary>
    private void OnBodyPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_monitor is { } monitor && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            e.Pointer.Capture(Body);
            var center = NotchPlacement.VisibleCenter(EdgeOf(monitor), SizeOf(_state).Width, _position);
            _drag = new DragSession(monitor, this.PointToScreen(e.GetPosition(this)).X, center, IsMoving: false);
        }
    }

    private void OnBodyMoved(object? sender, PointerEventArgs e)
    {
        if (_drag is not { } drag)
        {
            return;
        }

        var distance = (this.PointToScreen(e.GetPosition(this)).X - drag.PointerX) / drag.Monitor.Scale;
        if (!drag.IsMoving)
        {
            if (Math.Abs(distance) < DragThreshold)
            {
                return;
            }

            _drag = drag with { IsMoving = true };
            DragStarted?.Invoke(this, EventArgs.Empty);
        }

        _position = NotchPlacement.Drag(EdgeOf(drag.Monitor), NotchLayout.SizeOf(NotchState.Rest).Width, drag.Center, distance);
        Place(SizeOf(_state).Width);
    }

    private void EndDrag()
    {
        var hasMoved = _drag is { IsMoving: true };
        _drag = null;
        if (hasMoved)
        {
            Moved?.Invoke(this, _position);
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsTyping)
        {
            FocusManager?.Focus(null);
            e.Handled = true;
        }
    }

    private void UpdateTyping()
    {
        var isTyping = FocusManager?.GetFocusedElement() is TextBox;
        if (isTyping != IsTyping)
        {
            IsTyping = isTyping;
            TypingChanged?.Invoke(this, isTyping);
        }
    }

    private sealed record DragSession(MonitorInfo Monitor, int PointerX, double Center, bool IsMoving);
}
