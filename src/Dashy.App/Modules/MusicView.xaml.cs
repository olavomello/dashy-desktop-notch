using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Dashy.Core.Media;

namespace Dashy.App.Modules;

internal sealed partial class MusicView : UserControl
{
    private const string PlayGlyph = "\uE768";
    private const string PauseGlyph = "\uE769";

    private readonly DispatcherTimer _progressTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private MediaSnapshot _media = new();

    public MusicView()
    {
        InitializeComponent();
        _progressTimer.Tick += (_, _) => ShowProgress();
        IsVisibleChanged += (_, _) => UpdateProgressTimer();
        PreviousButton.Click += (_, _) => Requested?.Invoke(this, MediaCommand.Previous);
        ToggleButton.Click += (_, _) => Requested?.Invoke(this, MediaCommand.Toggle);
        NextButton.Click += (_, _) => Requested?.Invoke(this, MediaCommand.Next);
    }

    public event EventHandler<MediaCommand>? Requested;

    public void Show(MediaSnapshot media, ImageSource? cover)
    {
        _media = media;
        TitleText.Text = media.Title.Length > 0 ? media.Title : Strings.UntitledTrack;
        ArtistText.Text = media.Artist;
        ArtistText.Visibility = media.Artist.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Cover.Background = cover is null ? null : new ImageBrush(cover) { Stretch = Stretch.UniformToFill };
        ToggleButton.Content = media.IsPlaying ? PauseGlyph : PlayGlyph;
        AutomationProperties.SetName(ToggleButton, media.IsPlaying ? Strings.Pause : Strings.Play);
        ToggleButton.IsEnabled = media.CanToggle;
        PreviousButton.IsEnabled = media.CanGoPrevious;
        NextButton.IsEnabled = media.CanGoNext;
        Progress.Visibility = media.Duration > TimeSpan.Zero ? Visibility.Visible : Visibility.Collapsed;
        DurationText.Text = ClockFormat.Format(media.Duration);
        UpdateProgressTimer();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        ShowProgress();
    }

    private void UpdateProgressTimer()
    {
        _progressTimer.IsEnabled = IsVisible && _media.IsPlaying && _media.Duration > TimeSpan.Zero;
        ShowProgress();
    }

    private void ShowProgress()
    {
        var position = _media.PositionAt(DateTimeOffset.UtcNow);
        PositionText.Text = ClockFormat.Format(position);
        Played.Width = _media.Duration > TimeSpan.Zero ? Track.ActualWidth * (position / _media.Duration) : 0;
    }
}
