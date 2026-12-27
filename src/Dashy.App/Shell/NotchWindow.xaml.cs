using System.Globalization;
using System.Windows;
using System.Windows.Interop;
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

    public NotchWindow()
    {
        InitializeComponent();
        _handle = new WindowInteropHelper(this).EnsureHandle();
        NativeWindow.MakePassive(_handle);

        var size = NotchLayout.SizeOf(_state);
        (Body.Width, Body.Height) = (size.Width, size.Height);
        HideNow(Panel);
        HideNow(Activity);

        Body.MouseEnter += (_, _) => PointerEntered?.Invoke(this, EventArgs.Empty);
        Body.MouseLeave += (_, _) => PointerLeft?.Invoke(this, EventArgs.Empty);
    }

    public PanelView Modules => Panel;

    public event EventHandler? PointerEntered;

    public event EventHandler? PointerLeft;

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
    public void SetActivity(FrameworkElement? view) => Activity.Content = view;

    public void ShowState(NotchState state)
    {
        _state = state;
        if (state != NotchState.Hidden)
        {
            Show();
        }

        // Without a start value, each animation continues from the current size when interrupted.
        var size = NotchLayout.SizeOf(state);
        var height = Animate(size.Height, ResizeTime);
        height.Completed += (_, _) => HideWhenDone();
        Body.BeginAnimation(WidthProperty, Animate(size.Width, ResizeTime));
        Body.BeginAnimation(HeightProperty, height);
        Fade(ClockText, NotchLayout.IsClockVisible(state));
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

    private void HideWhenDone()
    {
        if (_state == NotchState.Hidden)
        {
            Hide();
        }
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
}
