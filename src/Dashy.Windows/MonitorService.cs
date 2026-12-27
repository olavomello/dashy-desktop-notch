using Dashy.Core.Platform;
using Dashy.Windows.Interop;
using Dashy.Windows.Monitors;

namespace Dashy.Windows;

/// <summary>
/// Lists the monitors and reports changes. Create and dispose it on a thread that pumps messages, which is also
/// where <see cref="Changed"/> is raised.
/// </summary>
public sealed class MonitorService : IMonitorService, IDisposable
{
    internal const uint SettingChange = 0x001A; // Covers the work area.
    internal const uint DisplayChange = 0x007E;
    internal const uint DpiChanged = 0x02E0;

    private readonly Func<IReadOnlyList<MonitorInfo>> _read;
    private readonly HiddenWindow _window;
    private volatile IReadOnlyList<MonitorInfo> _monitors;

    public MonitorService()
        : this(MonitorReader.Read)
    {
    }

    internal MonitorService(Func<IReadOnlyList<MonitorInfo>> read)
    {
        _read = read;
        _monitors = read();
        _window = new HiddenWindow(OnMessage, receivesBroadcasts: true);
    }

    public event EventHandler? Changed;

    public IReadOnlyList<MonitorInfo> Monitors => _monitors;

    internal nint WindowHandle => _window.Handle;

    public void Dispose() => _window.Dispose();

    private void OnMessage(uint message, nint wParam, nint lParam)
    {
        if (message is not (SettingChange or DisplayChange or DpiChanged))
        {
            return;
        }

        var current = _read();
        if (current.SequenceEqual(_monitors))
        {
            return;
        }

        _monitors = current;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
