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

    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(1);

    private readonly PlayerLoop _loop;
    private readonly CancellationTokenSource _stop = new();
    private volatile bool _isSessionStale = true;
    private volatile bool _isTrackStale = true;
    private volatile Session? _session;
    private volatile MediaSnapshot? _current;
    private SessionManager? _manager;
    private MediaSnapshot _track = new();

    public MediaService()
    {
        _loop = new PlayerLoop(RefreshAsync, OnPlayerLost, RetryAfter);
        _ = Task.Run(RunAsync);
    }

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
        catch (Exception e) when (PlayerLoop.IsPlayerGone(e))
        {
            Signal();
        }
    }

    public void Dispose() => _stop.Cancel();

    private async Task RunAsync()
    {
        try
        {
            _manager = await SessionManager.RequestAsync();
            _manager.CurrentSessionChanged += OnSessionChanged;
            Signal();
            await _loop.RunAsync(_stop.Token);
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
            if (_manager is not null)
            {
                _manager.CurrentSessionChanged -= OnSessionChanged;
            }
        }
    }

    private async Task RefreshAsync()
    {
        if (_isSessionStale)
        {
            _isSessionStale = false;
            Follow(_manager?.GetCurrentSession());
            _isTrackStale = true;
        }

        Publish(_session is { } session ? await ReadAsync(session) : null);
    }

    /// <summary>The next reading starts over, since any part of this one may be missing.</summary>
    private void OnPlayerLost()
    {
        _isSessionStale = true;
        Publish(null);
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

        var now = DateTimeOffset.UtcNow;
        var media = _track with
        {
            IsPlaying = playback.PlaybackStatus == PlaybackStatus.Playing,
            CanToggle = playback.Controls.IsPlayPauseToggleEnabled || playback.Controls.IsPlayEnabled || playback.Controls.IsPauseEnabled,
            CanGoNext = playback.Controls.IsNextEnabled,
            CanGoPrevious = playback.Controls.IsPreviousEnabled,
            MeasuredAt = now,
            Rate = playback.PlaybackRate ?? 1,
        };

        // Not every player tells the time.
        if (session.GetTimelineProperties() is not { } timeline)
        {
            return media;
        }

        var isMeasured = timeline.LastUpdatedTime > now.AddDays(-1) && timeline.LastUpdatedTime <= now;
        return media with
        {
            Duration = timeline.EndTime - timeline.StartTime,
            Position = timeline.Position - timeline.StartTime,
            MeasuredAt = isMeasured ? timeline.LastUpdatedTime : now,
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
        catch (Exception e) when (PlayerLoop.IsPlayerGone(e))
        {
            return null;
        }
    }

    private void Follow(Session? session)
    {
        if (_session is { } old)
        {
            _session = null;
            Leave(old);
        }

        if (session is not null)
        {
            session.MediaPropertiesChanged += OnTrackChanged;
            session.PlaybackInfoChanged += OnPlaybackChanged;
            session.TimelinePropertiesChanged += OnTimelineChanged;
            _session = session;
        }
    }

    private void Leave(Session session)
    {
        try
        {
            session.MediaPropertiesChanged -= OnTrackChanged;
            session.PlaybackInfoChanged -= OnPlaybackChanged;
            session.TimelinePropertiesChanged -= OnTimelineChanged;
        }
        catch (Exception e) when (PlayerLoop.IsPlayerGone(e))
        {
            // It closed, so it reports nothing more.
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

    private void Signal() => _loop.Signal();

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
