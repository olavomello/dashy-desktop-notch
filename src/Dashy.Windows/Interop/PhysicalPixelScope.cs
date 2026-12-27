namespace Dashy.Windows.Interop;

/// <summary>
/// Makes Windows report real pixels on this thread until disposed, whatever the process declares about scaling.
/// </summary>
internal readonly ref struct PhysicalPixelScope
{
    private const nint PerMonitorAwareV2 = -4;

    private readonly nint _previous;

    public PhysicalPixelScope() => _previous = NativeMethods.SetThreadDpiAwarenessContext(PerMonitorAwareV2);

    public void Dispose()
    {
        if (_previous != 0)
        {
            _ = NativeMethods.SetThreadDpiAwarenessContext(_previous);
        }
    }
}
