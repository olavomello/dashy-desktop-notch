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
    private readonly IVolumeService _volume;
    private MediaSnapshot _media = new();

    public MusicView(IVolumeService volume)
    {
        _volume = volume;
        InitializeComponent();
        _progressTimer.Tick += (_, _) => ShowProgress();
        Track.SizeChanged += (_, _) => ShowProgress();
        IsVisibleChanged += (_, _) => UpdateProgressTimer();
        NothingText.Text = Strings.NothingPlaying;
        OpenButton.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        MoreButton.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        PlayerArea.Background = Brushes.Transparent; // So the wheel works between the controls too.
        PlayerArea.MouseWheel += (_, e) => Volume.Turn(e.Delta);
        PreviousButton.Click += (_, _) => Requested?.Invoke(this, MediaCommand.Previous);
        ToggleButton.Click += (_, _) => Requested?.Invoke(this, MediaCommand.Toggle);
        NextButton.Click += (_, _) => Requested?.Invoke(this, MediaCommand.Next);
    }

    public event EventHandler<MediaCommand>? Requested;

    /// <summary>The user wants to open Spotify.</summary>
    public event EventHandler? OpenRequested;

    /// <summary>Offers the way back to Spotify while it runs, and to open it again when it is gone.</summary>
    public void ShowSpotify(bool isRunning)
    {
        MoreButton.Visibility = isRunning ? Visibility.Visible : Visibility.Collapsed;
        NothingText.Text = Strings.NothingPlaying;
    }

    /// <summary>Tells what to do after trying to open Spotify.</summary>
    public void ShowOpened(bool hasOpened) => NothingText.Text = hasOpened ? Strings.SpotifyOpened : Strings.SpotifyNotOpened;

    /// <summary>Offers to start some music, when no player is open.</summary>
    public void ShowNothing()
    {
        if (PlayerArea.Visibility == Visibility.Visible)
        {
            NothingText.Text = Strings.NothingPlaying;
        }

        _media = new MediaSnapshot();
        SwitchTo(NothingArea);
        UpdateProgressTimer();
    }

    public void Show(MediaSnapshot media, ImageSource? cover)
    {
        _media = media;
        SwitchTo(PlayerArea);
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
        Volume.Follow(_volume, media.Source);
        UpdateProgressTimer();
    }

    private void SwitchTo(UIElement area)
    {
        PlayerArea.Visibility = area == PlayerArea ? Visibility.Visible : Visibility.Collapsed;
        NothingArea.Visibility = area == NothingArea ? Visibility.Visible : Visibility.Collapsed;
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
