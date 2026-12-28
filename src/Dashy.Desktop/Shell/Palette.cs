using Avalonia.Controls;
using Avalonia.Media;
using Dashy.Core.Settings;

namespace Dashy.Desktop.Shell;

/// <summary>Gives the colors of a theme to the app, as resources.</summary>
internal static class Palette
{
    public static void Apply(CardTheme theme, IResourceDictionary resources)
    {
        var colors = CardColors.Of(theme);
        Set(nameof(colors.Surface), colors.Surface);
        Set(nameof(colors.Raised), colors.Raised);
        Set(nameof(colors.Pressed), colors.Pressed);
        Set(nameof(colors.Ink), colors.Ink);
        Set(nameof(colors.Muted), colors.Muted);
        Set(nameof(colors.Accent), colors.Accent);
        Set(nameof(colors.OnAccent), colors.OnAccent);

        void Set(string name, int color) => resources[name] = Brush(color);
    }

    public static IBrush Brush(int color) => new SolidColorBrush(0xFF000000 | (uint)color).ToImmutable();
}
