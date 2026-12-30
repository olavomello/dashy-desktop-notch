using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Dashy.App.Panel;
using Dashy.Core.Notch;
using Dashy.Core.Platform;

namespace Dashy.App.Shell;

/// <summary>
/// The notch itself. The window keeps the size of the largest state, because resizing a transparent
/// window stutters. Only the shape inside it is animated, and the rest lets clicks through.
/// </summary>
internal sealed partial class NotchWindow : Window
{
    /// <summary>A shorter movement is still a click.</summary>
    private const double DragThreshold = 6;

    private static readonly TimeSpan ResizeTime = TimeSpan.FromMilliseconds(320);
    private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(140);

    private static readonly CubicEase Ease = new() { EasingMode = EasingMode.EaseOut };

    private readonly IntPtr _handle;
    private NotchState _state = NotchState.Rest;
    private MonitorInfo? _monitor;
    private double _position;
    private bool _activityHidesClock;
    private NotchStage? _stage;
    private TypingSession? _typing;
    private DragSession? _drag;

    public NotchWindow()
    {
        InitializeComponent();
        _handle = new WindowInteropHelper(this).EnsureHandle();
        NativeWindow.MakePassive(_handle);

        var size = NotchLayout.SizeOf(_state);
        (Body.Width, Body.Height) = (size.Width, size.Height);
        HideNow(Panel);
        HideNow(Activity);
        HideNow(Stage);

        PreviewMouseLeftButtonDown += OnMouseDown;
        PreviewKeyDown += OnKeyDown;
        Deactivated += (_, _) => EndTyping(isLeaving: true);
        Body.MouseLeftButtonDown += OnBodyPressed;
        Body.MouseMove += (_, _) => FollowPointer();
        Body.MouseLeftButtonUp += (_, _) =>
        {
            FollowPointer();
            Body.ReleaseMouseCapture();
        };
        Body.LostMouseCapture += OnBodyReleased;
        Body.MouseEnter += (_, _) => PointerEntered?.Invoke(this, EventArgs.Empty);
        Body.MouseLeave += (_, _) => PointerLeft?.Invoke(this, EventArgs.Empty);
    }

    public PanelView Modules => Panel;

    /// <summary>Where files can be dropped.</summary>
    public UIElement DropArea => Body;

    public event EventHandler? PointerEntered;

    public event EventHandler? PointerLeft;

    /// <summary>Raised with true when the user starts typing in the notch, and with false when it ends.</summary>
    public event EventHandler<bool>? TypingChanged;

    /// <summary>The user started to move the notch.</summary>
    public event EventHandler? DragStarted;

    /// <summary>The user moved the notch to this position, from 0 to 1.</summary>
    public event EventHandler<double>? Moved;

    public void PlaceOn(MonitorInfo monitor, double position)
    {
        (_monitor, _position) = (monitor, position);
        Place();
    }

    public void ShowTime(DateTime now)
    {
        ClockText.Text = now.ToString("t", CultureInfo.CurrentCulture);
        Panel.ShowTime(now);
    }

    /// <summary>Chooses what the closed notch shows beside the clock.</summary>
    public void SetActivity(FrameworkElement? view, bool hidesClock)
    {
        (Activity.Content, _activityHidesClock) = (view, hidesClock);
        ShowClock();
    }

    /// <summary>What fills the notch while it is presenting. It may change size meanwhile.</summary>
    public void SetStage(NotchStage? stage)
    {
        _stage = stage;
        NativeWindow.SetPrivate(_handle, stage is { IsPrivate: true });
        if (stage is not null)
        {
            Stage.Content = stage.View;
            if (_state == NotchState.Presenting)
            {
                ShowState(_state);
            }
        }
    }

    /// <summary>Gives the keyboard back to the app the user was in, when they were typing here.</summary>
    public void EndTyping() => EndTyping(isLeaving: false);

    public void ShowState(NotchState state)
    {
        _state = state;
        if (state != NotchState.Hidden)
        {
            Show();
        }

        if (!NotchLayout.IsPanelVisible(state))
        {
            EndTyping(isLeaving: false);
        }

        // Without a start value, each animation continues from the current size when interrupted.
        var size = SizeOf(state);
        var height = Animate(size.Height, ResizeTime);
        height.Completed += (_, _) => HideWhenDone();
        Body.BeginAnimation(MarginProperty, new ThicknessAnimation(MarginFor(size.Width), Duration(ResizeTime)) { EasingFunction = Ease });
        Body.BeginAnimation(WidthProperty, Animate(size.Width, ResizeTime));
        Body.BeginAnimation(HeightProperty, height);
        ShowClock();
        Fade(Activity, state == NotchState.Activity);
        Fade(Panel, NotchLayout.IsPanelVisible(state));
        Fade(Stage, state == NotchState.Presenting);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);

        // Windows resizes the window when the scaling changes, so put it back afterwards.
        Dispatcher.BeginInvoke(Place);
    }

    private static DoubleAnimation Animate(double to, TimeSpan duration) =>
        new(to, Duration(duration)) { EasingFunction = Ease };

    private static TimeSpan Duration(TimeSpan duration) => SystemParameters.ClientAreaAnimation ? duration : TimeSpan.Zero;

    private static void HideNow(UIElement element) => (element.Opacity, element.Visibility) = (0, Visibility.Hidden);

    /// <summary>Also hides what faded out, so nothing keeps animating or updating behind the notch.</summary>
    private static void Fade(UIElement element, bool isVisible)
    {
        if (isVisible)
        {
            element.Visibility = Visibility.Visible;
        }

        element.IsHitTestVisible = isVisible;
        var fade = Animate(isVisible ? 1 : 0, FadeTime);
        fade.Completed += (_, _) =>
        {
            if (!element.IsHitTestVisible)
            {
                element.Visibility = Visibility.Hidden;
            }
        };
        element.BeginAnimation(OpacityProperty, fade);
    }

    private void ShowClock() =>
        Fade(ClockText, NotchLayout.IsClockVisible(_state) && !(_state == NotchState.Activity && _activityHidesClock));

    private void HideWhenDone()
    {
        if (_state == NotchState.Hidden)
        {
            Hide();
        }
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && FindTextBox(source) is { } box && _typing is null)
        {
            _typing = new TypingSession(NativeWindow.GetForegroundWindow());
            NativeWindow.SetFocusable(_handle, true);
            Activate();
            box.Focus();
            TypingChanged?.Invoke(this, true);
        }
    }

    private Size SizeOf(NotchState state) => state == NotchState.Presenting && _stage is { } stage ? stage.Size : NotchLayout.SizeOf(state);

    private Thickness MarginFor(double width) => _monitor is { } monitor
        ? new(NotchPlacement.OffsetInWindow(EdgeOf(monitor), NotchLayout.Largest.Width, width, _position), 0, 0, 0)
        : default;

    private static double EdgeOf(MonitorInfo monitor) => monitor.Bounds.Width / monitor.Scale;

    /// <summary>Buttons, text and shelf items handle the press themselves, so this is only for empty areas.</summary>
    private void OnBodyPressed(object sender, MouseButtonEventArgs e)
    {
        if (_monitor is { } monitor && Body.CaptureMouse())
        {
            var center = NotchPlacement.VisibleCenter(EdgeOf(monitor), SizeOf(_state).Width, _position);

            // Where the press happened. By now the pointer itself may already be somewhere else.
            var pressedAt = (int)PointToScreen(e.GetPosition(this)).X;
            _drag = new DragSession(monitor, pressedAt, center, IsMoving: false);
        }
    }

    private void FollowPointer()
    {
        if (_drag is not { } drag)
        {
            return;
        }

        var distance = (NativeWindow.PointerX() - drag.PointerX) / drag.Monitor.Scale;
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
        Place();
    }

    private void OnBodyReleased(object sender, MouseEventArgs e)
    {
        if (_drag is { IsMoving: true })
        {
            Moved?.Invoke(this, _position);
        }

        _drag = null;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _typing is not null)
        {
            EndTyping(isLeaving: false);
            e.Handled = true;
        }
    }

    /// <param name="isLeaving">The user already went to another window, so there is no focus to give back.</param>
    private void EndTyping(bool isLeaving)
    {
        if (_typing is not { } session)
        {
            return;
        }

        _typing = null;
        Keyboard.ClearFocus();
        NativeWindow.SetFocusable(_handle, false);
        if (!isLeaving)
        {
            NativeWindow.SetForegroundWindow(session.PreviousWindow);
        }

        TypingChanged?.Invoke(this, false);
    }

    private static TextBox? FindTextBox(DependencyObject source)
    {
        DependencyObject? current = source;
        while (current is Visual and not TextBox)
        {
            current = VisualTreeHelper.GetParent(current);
        }

        return current as TextBox;
    }

    private void Place()
    {
        if (_monitor is not { } monitor)
        {
            return;
        }

        var width = (int)Math.Ceiling(NotchLayout.Largest.Width * monitor.Scale);
        var height = (int)Math.Ceiling(NotchLayout.Largest.Height * monitor.Scale);
        NativeWindow.Move(_handle, NotchPlacement.Place(monitor.Bounds, width, height, _position));
        Body.BeginAnimation(MarginProperty, null);
        Body.Margin = MarginFor(SizeOf(_state).Width);
    }

    private sealed record TypingSession(IntPtr PreviousWindow);

    private sealed record DragSession(MonitorInfo Monitor, int PointerX, double Center, bool IsMoving);
}
