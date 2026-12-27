namespace Dashy.Core.Platform;

public interface IGlobalShortcutService : IDisposable
{
    /// <summary>Replaces the current shortcut. Returns false, keeping the current one, when another app holds it.</summary>
    bool TryRegister(Shortcut shortcut);

    void Unregister();

    /// <summary>May arrive on any thread.</summary>
    event EventHandler? Pressed;
}
