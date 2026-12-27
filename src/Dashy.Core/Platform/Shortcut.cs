namespace Dashy.Core.Platform;

[Flags]
public enum ShortcutModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Windows = 8,
}

/// <param name="VirtualKey">Windows virtual key code.</param>
public sealed record Shortcut(ShortcutModifiers Modifiers, int VirtualKey);
