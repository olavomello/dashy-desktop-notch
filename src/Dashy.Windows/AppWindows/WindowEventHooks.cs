using Dashy.Windows.Interop;

namespace Dashy.Windows.AppWindows;

/// <summary>
/// Reports events that may change which windows are visible, outside this process. Create and dispose it on one
/// thread that pumps messages.
/// </summary>
internal sealed class WindowEventHooks : IDisposable
{
    private const uint OutOfContextSkipOwnProcess = 2;
    private const uint RootAncestor = 2;

    private static readonly (uint First, uint Last)[] EventRanges =
    [
        (0x0003, 0x0003), // Foreground
        (0x0016, 0x0017), // Minimize start and end
        (0x8001, 0x8003), // Destroy, show, hide
        (0x800B, 0x800B), // Location, which includes maximize and restore
        (0x8017, 0x8018), // Cloaked and uncloaked, as when switching virtual desktops
    ];

    private readonly Action<nint> _onEvent;
    private readonly WinEventCallback _callback; // Windows keeps only the raw pointer, so this field keeps it alive.
    private readonly List<nint> _hooks = [];

    /// <param name="onEvent">Receives the window, which may no longer exist.</param>
    public WindowEventHooks(Action<nint> onEvent)
    {
        _onEvent = onEvent;
        _callback = OnNativeEvent;
        foreach (var (first, last) in EventRanges)
        {
            var hook = NativeMethods.SetWinEventHook(first, last, 0, _callback, 0, 0, OutOfContextSkipOwnProcess);
            if (hook == 0)
            {
                Dispose();
                throw new InvalidOperationException("Windows refused to report window events.");
            }

            _hooks.Add(hook);
        }
    }

    public void Dispose()
    {
        foreach (var hook in _hooks)
        {
            _ = NativeMethods.UnhookWinEvent(hook);
        }

        _hooks.Clear();
    }

    private void OnNativeEvent(
        nint hook, uint eventType, nint window, int objectId, int childId, uint thread, uint time)
    {
        // Zero means the window itself. Others are the caret, the pointer, scroll bars and items inside it.
        if (window == 0 || objectId != 0 || childId != 0)
        {
            return;
        }

        var root = NativeMethods.GetAncestor(window, RootAncestor);
        if (root == window || root == 0)
        {
            _onEvent(window);
        }
    }
}
