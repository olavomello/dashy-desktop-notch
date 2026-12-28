using Avalonia.Controls;
using Avalonia.Platform;

namespace Dashy.Desktop.Shell;

internal static class TrayMenu
{
    public static TrayIcon Create(IEnumerable<(string Text, Action Run)> actions)
    {
        var menu = new NativeMenu();
        foreach (var (text, run) in actions)
        {
            var item = new NativeMenuItem(text);
            item.Click += (_, _) => run();
            menu.Add(item);
        }

        return new TrayIcon { Icon = AppIcon(), ToolTipText = "Dashy", Menu = menu, IsVisible = true };
    }

    public static WindowIcon AppIcon()
    {
        using var file = AssetLoader.Open(new Uri("avares://Dashy.Desktop/Assets/Dashy.ico"));
        return new WindowIcon(file);
    }
}
