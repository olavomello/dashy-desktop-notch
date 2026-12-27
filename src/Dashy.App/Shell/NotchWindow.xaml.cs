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
    private static readonly TimeSpan ResizeTime = TimeSpan.FromMilliseconds(320);
    private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(140);

    private readonly IntPtr _handle;
    private NotchState _state = NotchState.Rest;
    private MonitorInfo? _monitor;
    private double _position;
    private bool _activityHidesClock;
    private TypingSession? _typing;

    public NotchWindow()
    {
        InitializeComponent();
        _handle = new WindowInteropHelper(this).EnsureHandle();
        NativeWindow.MakePassive(_handle);

        var size = NotchLayout.SizeOf(_state);
        (Body.Width, Body.Height) = (size.Width, size.Height);
        HideNow(Panel);
        HideNow(Activity);

        PreviewMouseLeftButtonDown += OnMouseDown;
        PreviewKeyDown += OnKeyDown;
        Deactivated += (_, _) => EndTyping(isLeaving: true);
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
        var size = NotchLayout.SizeOf(state);
        var height = Animate(size.Height, ResizeTime);
        height.Completed += (_, _) => HideWhenDone();
        Body.BeginAnimation(WidthProperty, Animate(size.Width, ResizeTime));
        Body.BeginAnimation(HeightProperty, height);
        ShowClock();
        Fade(Activity, state == NotchState.Activity);
        Fade(Panel, NotchLayout.IsPanelVisible(state));
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);

        // Windows resizes the window when the scaling changes, so put it back afterwards.
        Dispatcher.BeginInvoke(Place);
    }

    private static DoubleAnimation Animate(double to, TimeSpan duration) =>
        new(to, SystemParameters.ClientAreaAnimation ? duration : TimeSpan.Zero)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };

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
    }

    private sealed record TypingSession(IntPtr PreviousWindow);
}
