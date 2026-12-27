using System.Runtime.InteropServices;
using System.Threading.Channels;
using Dashy.Core.Media;
using Windows.Media.Control;
using Windows.Storage.Streams;
using PlaybackStatus = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using SessionManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Dashy.Windows;

/// <summary>Follows the media session Windows reports as current. One loop reads it, so readings never overlap.</summary>
public sealed class MediaService : IMediaService
{
    private const int MaxCoverBytes = 8 * 1024 * 1024;

    private readonly Channel<bool> _signals = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    private readonly CancellationTokenSource _stop = new();
    private volatile bool _isSessionStale = true;
    private volatile bool _isTrackStale = true;
    private volatile Session? _session;
    private volatile MediaSnapshot? _current;
    private MediaSnapshot _track = new();

    public MediaService() => _ = Task.Run(RunAsync);

    public event EventHandler? Changed;

    public MediaSnapshot? Current => _current;

    public Exception? Failure { get; private set; }

    public async Task SendAsync(MediaCommand command)
    {
        if (_session is not { } session)
        {
            return;
        }

        try
        {
            _ = command switch
            {
                MediaCommand.Toggle => await session.TryTogglePlayPauseAsync(),
                MediaCommand.Next => await session.TrySkipNextAsync(),
                MediaCommand.Previous => await session.TrySkipPreviousAsync(),
                _ => throw new ArgumentOutOfRangeException(nameof(command), command, null),
            };
        }
        catch (Exception e) when (IsPlayerGone(e))
        {
            Signal();
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _signals.Writer.TryComplete();
    }

    /// <summary>The player can close between any two calls.</summary>
    private static bool IsPlayerGone(Exception e) =>
        e is COMException or InvalidOperationException or IOException or UnauthorizedAccessException or FileNotFoundException;

    private async Task RunAsync()
    {
        SessionManager? manager = null;
        try
        {
            manager = await SessionManager.RequestAsync();
            manager.CurrentSessionChanged += OnSessionChanged;
            Signal();
            await foreach (var _ in _signals.Reader.ReadAllAsync(_stop.Token))
            {
                await RefreshAsync(manager);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal end.
        }
        catch (Exception e)
        {
            // Nobody awaits this loop, so a failure is published instead of lost.
            Failure = e;
            Publish(null);
        }
        finally
        {
            Follow(null);
            if (manager is not null)
            {
                manager.CurrentSessionChanged -= OnSessionChanged;
            }
        }
    }

    private async Task RefreshAsync(SessionManager manager)
    {
        try
        {
            if (_isSessionStale)
            {
                _isSessionStale = false;
                Follow(manager.GetCurrentSession());
                _isTrackStale = true;
            }

            Publish(_session is { } session ? await ReadAsync(session) : null);
        }
        catch (Exception e) when (IsPlayerGone(e))
        {
            Publish(null);
        }
    }

    private async Task<MediaSnapshot?> ReadAsync(Session session)
    {
        var playback = session.GetPlaybackInfo();
        if (playback is null || playback.PlaybackStatus == PlaybackStatus.Closed)
        {
            return null;
        }

        if (_isTrackStale)
        {
            _isTrackStale = false;
            var properties = await session.TryGetMediaPropertiesAsync();
            _track = new MediaSnapshot
            {
                Source = session.SourceAppUserModelId ?? "",
                Title = properties?.Title ?? "",
                Artist = properties?.Artist ?? "",
                Cover = await ReadCoverAsync(properties?.Thumbnail),
            };
        }

        var timeline = session.GetTimelineProperties();
        var now = DateTimeOffset.UtcNow;
        var isMeasured = timeline.LastUpdatedTime > now.AddDays(-1) && timeline.LastUpdatedTime <= now;
        return _track with
        {
            IsPlaying = playback.PlaybackStatus == PlaybackStatus.Playing,
            CanToggle = playback.Controls.IsPlayPauseToggleEnabled || playback.Controls.IsPlayEnabled || playback.Controls.IsPauseEnabled,
            CanGoNext = playback.Controls.IsNextEnabled,
            CanGoPrevious = playback.Controls.IsPreviousEnabled,
            Duration = timeline.EndTime - timeline.StartTime,
            Position = timeline.Position - timeline.StartTime,
            MeasuredAt = isMeasured ? timeline.LastUpdatedTime : now,
            Rate = playback.PlaybackRate ?? 1,
        };
    }

    /// <summary>A track without a readable cover is still worth showing.</summary>
    private static async Task<byte[]?> ReadCoverAsync(IRandomAccessStreamReference? reference)
    {
        if (reference is null)
        {
            return null;
        }

        try
        {
            using var source = await reference.OpenReadAsync();
            if (source.Size is 0 or > MaxCoverBytes)
            {
                return null;
            }

            using var stream = source.AsStreamForRead();
            var bytes = new byte[(int)source.Size];
            await stream.ReadExactlyAsync(bytes);
            return bytes;
        }
        catch (Exception e) when (IsPlayerGone(e))
        {
            return null;
        }
    }

    private void Follow(Session? session)
    {
        if (_session is { } old)
        {
            old.MediaPropertiesChanged -= OnTrackChanged;
            old.PlaybackInfoChanged -= OnPlaybackChanged;
            old.TimelinePropertiesChanged -= OnTimelineChanged;
        }

        _session = session;
        if (session is not null)
        {
            session.MediaPropertiesChanged += OnTrackChanged;
            session.PlaybackInfoChanged += OnPlaybackChanged;
            session.TimelinePropertiesChanged += OnTimelineChanged;
        }
    }

    private void Publish(MediaSnapshot? snapshot)
    {
        if (_stop.IsCancellationRequested || (snapshot is null && _current is null && Failure is null))
        {
            return;
        }

        _current = snapshot;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Signal() => _signals.Writer.TryWrite(true);

    private void OnSessionChanged(SessionManager sender, CurrentSessionChangedEventArgs e)
    {
        _isSessionStale = true;
        Signal();
    }

    private void OnTrackChanged(Session sender, MediaPropertiesChangedEventArgs e)
    {
        _isTrackStale = true;
        Signal();
    }

    private void OnPlaybackChanged(Session sender, PlaybackInfoChangedEventArgs e) => Signal();

    private void OnTimelineChanged(Session sender, TimelinePropertiesChangedEventArgs e) => Signal();
}
