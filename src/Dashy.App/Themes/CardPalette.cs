using System.Windows;
using System.Windows.Media;
using Dashy.Core.Settings;

namespace Dashy.App.Themes;

/// <summary>The colors of one theme, ready for WPF. See <see cref="CardColors"/> for what each one is for.</summary>
internal sealed record CardPalette(Color Surface, Color Raised, Color Pressed, Color Ink, Color Muted, Color Accent, Color OnAccent)
{
    public static CardPalette Of(CardTheme theme) => From(CardColors.Of(theme));

    /// <summary>Changes the colors of everything that uses these resources.</summary>
    public void ApplyTo(ResourceDictionary resources)
    {
        Set(nameof(Surface), Surface);
        Set(nameof(Raised), Raised);
        Set(nameof(Pressed), Pressed);
        Set(nameof(Ink), Ink);
        Set(nameof(Muted), Muted);
        Set(nameof(Accent), Accent);
        Set(nameof(OnAccent), OnAccent);

        void Set(string name, Color color) => resources[name] = Brush(color);
    }

    public static Brush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static CardPalette From(CardColors colors) => new(
        Rgb(colors.Surface), Rgb(colors.Raised), Rgb(colors.Pressed), Rgb(colors.Ink), Rgb(colors.Muted), Rgb(colors.Accent), Rgb(colors.OnAccent));

    private static Color Rgb(int value) => Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
}
