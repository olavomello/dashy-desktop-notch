using Dashy.Core.Platform;

namespace Dashy.Desktop.Integration;

/// <summary>There is no global shortcut here yet: macOS asks for a permission and Wayland does not allow it.</summary>
internal sealed class NoShortcuts : IGlobalShortcutService
{
    public event EventHandler? Pressed
    {
        add { }
        remove { }
    }

    public bool TryRegister(Shortcut shortcut) => false;

    public void Unregister()
    {
    }

    public void Dispose()
    {
    }
}
