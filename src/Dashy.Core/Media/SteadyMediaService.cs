namespace Dashy.Core.Media;

/// <summary>
/// Hides short gaps in what the system reports. Between two tracks Windows may say for an instant that nothing can
/// be controlled, and without this the music would vanish from the screen on every change of track.
/// </summary>
public sealed class SteadyMediaService : IMediaService
{
    public static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(2);

    private readonly Lock _lock = new();
    private readonly IMediaService _media;
    private readonly TimeProvider _time;
    private MediaSnapshot? _current;
    private ITimer? _gap;

    /// <summary>Takes ownership of <paramref name="media"/>.</summary>
    public SteadyMediaService(IMediaService media, TimeProvider time)
    {
        (_media, _time) = (media, time);
        _media.Changed += OnChanged;
        OnChanged(this, EventArgs.Empty);
    }

    public event EventHandler? Changed;

    public MediaSnapshot? Current
    {
        get
        {
            lock (_lock)
            {
                return _current;
            }
        }
    }

    public Exception? Failure => _media.Failure;

    public Task SendAsync(MediaCommand command) => _media.SendAsync(command);

    public void Dispose()
    {
        _media.Changed -= OnChanged;
        lock (_lock)
        {
            StopWaiting();
        }

        _media.Dispose();
    }

    private void OnChanged(object? sender, EventArgs e)
    {
        lock (_lock)
        {
            var next = _media.Current;
            if (next is null && _current is not null && _media.Failure is null)
            {
                _gap ??= _time.CreateTimer(_ => EndGap(), null, Tolerance, Timeout.InfiniteTimeSpan);
                return;
            }

            StopWaiting();
            _current = next;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void StopWaiting()
    {
        _gap?.Dispose();
        _gap = null;
    }

    private void EndGap()
    {
        lock (_lock)
        {
            // The music may have come back while this was waiting for its turn.
            if (_gap is null)
            {
                return;
            }

            StopWaiting();
            _current = null;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
