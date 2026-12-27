using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.App.Spotify;
using Dashy.Core.Media;
using Dashy.Core.Notch;

namespace Dashy.App.Modules;

internal sealed class MusicModule : INotchModule
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly MusicView _view;
    private readonly MusicActivity _activityView = new();
    private readonly IMediaService _media;
    private readonly SpotifyPlayer _spotify;
    private readonly ErrorLog _log;
    private byte[]? _coverBytes;
    private ImageSource? _cover;

    public MusicModule(IMediaService media, IVolumeService volume, SpotifyPlayer spotify, ErrorLog log)
    {
        (_media, _spotify, _log) = (media, spotify, log);
        _view = new MusicView(volume);
        _view.Requested += async (_, command) => await _media.SendAsync(command);
        _view.OpenRequested += async (_, _) => await OpenSpotifyAsync();
        spotify.Changed += OnSpotifyChanged;
        _media.Changed += OnMediaChanged;
        Update();
    }

    public event EventHandler? Changed;

    public event EventHandler<MascotMood>? Reacted;

    public ModuleKind Kind => ModuleKind.Music;

    public string Name => Strings.Music;

    public string Glyph => "\uE8D6";

    public FrameworkElement Icon { get; } = new PlayerIcon { Width = 16, Height = 16 };

    public FrameworkElement View => _view;

    public FrameworkElement ActivityView => _activityView;

    public bool IsAvailable => !HasFailed;

    public bool HasActivity { get; private set; }

    public bool HasFailed { get; private set; }

    public MascotMood? Mood => HasActivity ? MascotMood.Music : null;

    public void Dispose()
    {
        _media.Changed -= OnMediaChanged;
        _spotify.Changed -= OnSpotifyChanged;
    }

    private async Task OpenSpotifyAsync()
    {
        Reacted?.Invoke(this, MascotMood.Action);
        var hasOpened = await _spotify.OpenAsync();
        _view.ShowOpened(hasOpened);
        if (!hasOpened)
        {
            Reacted?.Invoke(this, MascotMood.Confused);
        }
    }

    private void OnSpotifyChanged(object? sender, EventArgs e) => _view.ShowSpotify(_spotify.IsOpen);

    private void OnMediaChanged(object? sender, EventArgs e) => _dispatcher.BeginInvoke(Update);

    private void Update()
    {
        if (_media.Failure is { } failure && !HasFailed)
        {
            HasFailed = true;
            _log.Write("media", failure);
        }

        var current = _media.Current;
        HasActivity = current is { IsPlaying: true };
        if (current is not null)
        {
            if (!ReferenceEquals(current.Cover, _coverBytes))
            {
                _coverBytes = current.Cover;
                _cover = CoverImage.Decode(_coverBytes);
            }

            _view.Show(current, _cover);
            _activityView.Show(_cover);
        }
        else
        {
            _view.ShowNothing();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
