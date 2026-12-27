using Dashy.Core.Platform;
using Dashy.Windows.Interop;

namespace Dashy.Windows;

/// <summary>
/// Holds one system-wide shortcut. Use it only on the thread that created it, which must pump messages and is also
/// where <see cref="Pressed"/> is raised.
/// </summary>
public sealed class GlobalShortcutService : IGlobalShortcutService
{
    internal const uint HotKeyMessage = 0x0312;

    private const uint NoRepeat = 0x4000;
    private const int MaxVirtualKey = 0xFE;
    private const ShortcutModifiers AllModifiers =
        ShortcutModifiers.Alt | ShortcutModifiers.Control | ShortcutModifiers.Shift | ShortcutModifiers.Windows;

    private readonly HiddenWindow _window;
    private Shortcut? _current;

    public GlobalShortcutService() => _window = new HiddenWindow(OnMessage);

    public event EventHandler? Pressed;

    internal nint WindowHandle => _window.Handle;

    internal int CurrentId { get; private set; } = 1;

    /// <inheritdoc/>
    /// <remarks>Also returns false for a shortcut that Windows cannot register, such as an unknown key.</remarks>
    public bool TryRegister(Shortcut shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);
        ThrowIfUnusable();
        if (shortcut == _current)
        {
            return true;
        }

        if (shortcut.VirtualKey is < 1 or > MaxVirtualKey || (shortcut.Modifiers & ~AllModifiers) != 0)
        {
            return false;
        }

        // The new one is taken under the other identifier first, so the old one is never lost on failure.
        var newId = CurrentId == 1 ? 2 : 1;
        // ShortcutModifiers uses the same values as Windows.
        var modifiers = (uint)shortcut.Modifiers | NoRepeat;
        if (!NativeMethods.RegisterHotKey(_window.Handle, newId, modifiers, (uint)shortcut.VirtualKey))
        {
            return false;
        }

        Unregister();
        CurrentId = newId;
        _current = shortcut;
        return true;
    }

    public void Unregister()
    {
        ThrowIfUnusable();
        if (_current is not null)
        {
            _ = NativeMethods.UnregisterHotKey(_window.Handle, CurrentId);
            _current = null;
        }
    }

    public void Dispose()
    {
        if (_window.Handle != 0)
        {
            Unregister();
            _window.Dispose();
        }
    }

    private void ThrowIfUnusable()
    {
        ObjectDisposedException.ThrowIf(_window.Handle == 0, this);
        if (!_window.IsOwnedByCurrentThread)
        {
            throw new InvalidOperationException("The shortcut must be changed on the thread that created the service.");
        }
    }

    private void OnMessage(uint message, nint wParam, nint lParam)
    {
        if (message == HotKeyMessage && _current is not null && wParam == CurrentId)
        {
            Pressed?.Invoke(this, EventArgs.Empty);
        }
    }
}
