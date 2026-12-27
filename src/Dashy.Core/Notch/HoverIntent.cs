namespace Dashy.Core.Notch;

/// <summary>
/// Turns raw pointer movement into a decision to open or close, ignoring brief passes.
/// Call it from one thread. Changes are raised on the synchronization context it was created on.
/// </summary>
public sealed class HoverIntent : IDisposable
{
    public static readonly TimeSpan OpenDelay = TimeSpan.FromMilliseconds(150);
    public static readonly TimeSpan CloseDelay = TimeSpan.FromMilliseconds(300);
    public static readonly TimeSpan HoldTime = TimeSpan.FromSeconds(2);

    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly TimeProvider _time;
    private ITimer? _timer;
    private int _version;

    public HoverIntent(TimeProvider time) => _time = time;

    public event EventHandler? Changed;

    public bool IsActive { get; private set; }

    public void PointerEntered() => Schedule(true, OpenDelay);

    /// <summary>Forgets a pointer that just arrived, without closing what is open.</summary>
    public void Ignore() => Cancel();

    public void PointerLeft() => Schedule(false, CloseDelay);

    /// <summary>Active at once, for when the pointer is known to be there. It ends by itself unless the pointer moves.</summary>
    public void Hold()
    {
        Cancel();
        IsActive = true;
        Schedule(false, HoldTime);
    }

    /// <summary>Returns to inactive at once, without raising <see cref="Changed"/>.</summary>
    public void Reset()
    {
        Cancel();
        IsActive = false;
    }

    public void Dispose() => Cancel();

    private void Schedule(bool active, TimeSpan delay)
    {
        Cancel();
        if (active == IsActive)
        {
            return;
        }

        var version = _version;
        _timer = _time.CreateTimer(_ => Post(version, active), null, delay, Timeout.InfiniteTimeSpan);
    }

    private void Post(int version, bool active)
    {
        if (_context is null)
        {
            Apply(version, active);
        }
        else
        {
            _context.Post(_ => Apply(version, active), null);
        }
    }

    private void Apply(int version, bool active)
    {
        // A timer that fired just before it was cancelled must not win.
        if (version != _version)
        {
            return;
        }

        IsActive = active;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Cancel()
    {
        _version++;
        _timer?.Dispose();
        _timer = null;
    }
}
