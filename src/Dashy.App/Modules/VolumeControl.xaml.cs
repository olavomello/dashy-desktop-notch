using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Dashy.Core.Media;

namespace Dashy.App.Modules;

/// <summary>Volume of what is playing. It follows changes made elsewhere while it is on the screen.</summary>
internal sealed partial class VolumeControl : UserControl
{
    private const string MutedGlyph = "\uE74F";
    private const double WheelStep = 0.05;

    private static readonly string[] LevelGlyphs = ["\uE992", "\uE993", "\uE994", "\uE995"];

    private readonly DispatcherTimer _follow = new() { Interval = TimeSpan.FromSeconds(1) };
    private IVolumeService? _service;
    private string _source = "";
    private VolumeState _state = new(0, IsMuted: false, IsWholeComputer: false);
    private bool _isShowing;
    private bool _isSending;
    private bool _isWaiting;

    public VolumeControl()
    {
        InitializeComponent();
        MuteButton.Click += (_, _) => Change(_state with { IsMuted = !_state.IsMuted });
        Level.ValueChanged += (_, e) => OnLevelChanged(e.NewValue);
        _follow.Tick += (_, _) => Follow();
        IsVisibleChanged += (_, _) =>
        {
            _follow.IsEnabled = IsVisible;
            Follow();
        };
    }

    /// <param name="service">Reads and changes the volume.</param>
    /// <param name="source">The player.</param>
    public void Follow(IVolumeService service, string source)
    {
        var isNew = source != _source;
        (_service, _source) = (service, source);
        if (isNew)
        {
            Follow();
        }
    }

    /// <param name="delta">Turns of the mouse wheel, as Windows counts them.</param>
    public void Turn(int delta)
    {
        if (IsEnabled)
        {
            Level.Value += Math.Sign(delta) * WheelStep;
        }
    }

    private async void Follow()
    {
        if (!IsVisible || _service is not { } service || _isSending || Level.IsMouseCaptureWithin)
        {
            return;
        }

        var source = _source;
        var state = await Task.Run(() => service.Read(source));
        if (!_isSending && !Level.IsMouseCaptureWithin && source == _source)
        {
            IsEnabled = state is not null;
            Show(state ?? _state);
        }
    }

    private void OnLevelChanged(double level)
    {
        if (!_isShowing)
        {
            // Turning it up or down is also asking to hear it.
            Change(_state with { Level = level, IsMuted = false });
        }
    }

    /// <summary>Shows the change at once and sends the latest one, skipping those in between.</summary>
    private async void Change(VolumeState state)
    {
        Show(state);
        _isWaiting = true;
        if (_isSending || _service is not { } service)
        {
            return;
        }

        _isSending = true;
        while (_isWaiting)
        {
            _isWaiting = false;
            var (source, next) = (_source, _state);
            await Task.Run(() => service.Change(source, next.Level, next.IsMuted));
        }

        _isSending = false;
    }

    private void Show(VolumeState state)
    {
        _state = state;
        _isShowing = true;
        Level.Value = state.Level;
        _isShowing = false;
        Level.Opacity = state.IsMuted ? 0.4 : 1;
        MuteButton.Content = state.IsMuted ? MutedGlyph : LevelGlyphs[(int)Math.Ceiling(Math.Clamp(state.Level, 0, 1) * (LevelGlyphs.Length - 1))];
        ToolTip = state.IsWholeComputer ? Strings.VolumeOfComputer : Strings.VolumeOfPlayer;
        AutomationProperties.SetName(MuteButton, state.IsMuted ? Strings.Unmute : Strings.Mute);
    }
}
