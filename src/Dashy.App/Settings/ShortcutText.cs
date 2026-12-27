using System.Windows.Input;
using Dashy.Core.Platform;

namespace Dashy.App.Settings;

internal static class ShortcutText
{
    public static string Format(Shortcut shortcut)
    {
        var parts = new List<string>();
        AddIf(ShortcutModifiers.Control, "Ctrl");
        AddIf(ShortcutModifiers.Alt, "Alt");
        AddIf(ShortcutModifiers.Shift, "Shift");
        AddIf(ShortcutModifiers.Windows, "Win");
        parts.Add(KeyName(KeyInterop.KeyFromVirtualKey(shortcut.VirtualKey)));
        return string.Join("+", parts);

        void AddIf(ShortcutModifiers modifier, string name)
        {
            if (shortcut.Modifiers.HasFlag(modifier))
            {
                parts.Add(name);
            }
        }
    }

    /// <summary>Null while only modifier keys are pressed.</summary>
    public static Shortcut? FromKeys(Key key, ModifierKeys modifiers)
    {
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.None or Key.DeadCharProcessed or Key.ImeProcessed)
        {
            return null;
        }

        // Both enumerations use the same values as Windows.
        return new Shortcut((ShortcutModifiers)(int)modifiers, KeyInterop.VirtualKeyFromKey(key));
    }

    private static string KeyName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((int)key - (int)Key.D0).ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => key.ToString(),
    };
}
