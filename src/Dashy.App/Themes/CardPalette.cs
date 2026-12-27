using System.Windows;
using System.Windows.Media;
using Dashy.Core.Settings;

namespace Dashy.App.Themes;

/// <summary>The colors of one theme.</summary>
/// <param name="Surface">Behind everything.</param>
/// <param name="Raised">Cards, fields and buttons.</param>
/// <param name="Pressed">What is under the pointer, and empty bars.</param>
/// <param name="Ink">Main text.</param>
/// <param name="Muted">Text that matters less.</param>
/// <param name="Accent">What stands out.</param>
/// <param name="OnAccent">Text over the accent.</param>
internal sealed record CardPalette(Color Surface, Color Raised, Color Pressed, Color Ink, Color Muted, Color Accent, Color OnAccent)
{
    private static readonly Dictionary<CardTheme, CardPalette> Palettes = new()
    {
        [CardTheme.Classic] = From(0x000000, 0x262626, 0x3A3A3A, 0xFFFFFF, 0xA8A8A8, 0x5BE3B0, 0x000000),
        [CardTheme.Lavender] = From(0xE6DFF7, 0xD5CAF0, 0xC5B8E8, 0x2A2140, 0x483C62, 0x5B3FA8, 0xFFFFFF),
        [CardTheme.Olive] = From(0x2B2E17, 0x3B3F22, 0x4B5030, 0xF5F4E4, 0xC4C5A4, 0xC9D66B, 0x1E200E),
        [CardTheme.Ocean] = From(0x0B2536, 0x15374D, 0x204A65, 0xEAF6FF, 0xA6C6DA, 0x4FC3F7, 0x05202F),
        [CardTheme.Forest] = From(0x10261C, 0x1B3A2C, 0x284D3C, 0xEDF7F0, 0xA6C6B5, 0x7BD88F, 0x0A1E14),
        [CardTheme.Plum] = From(0x2C1230, 0x421F47, 0x562D5C, 0xFBEFFC, 0xD0AED4, 0xF08BD8, 0x2A0F2D),
        [CardTheme.Terracotta] = From(0x3A1A12, 0x52291E, 0x68382A, 0xFFF1EA, 0xE2BBAB, 0xFF9B73, 0x2E120B),
        [CardTheme.Mocha] = From(0x2A1F1A, 0x3C2E27, 0x4F3D34, 0xF8EFE7, 0xCBB6A8, 0xE0B084, 0x241A15),
        [CardTheme.Rose] = From(0xF9DFE3, 0xF1CBD2, 0xE8B9C2, 0x40161F, 0x6E3A46, 0xA02345, 0xFFFFFF),
        [CardTheme.Sand] = From(0xF1E7D3, 0xE4D6BB, 0xD6C5A3, 0x33291A, 0x584A30, 0x82450F, 0xFFFFFF),
    };

    public static CardPalette Of(CardTheme theme) => Palettes[theme];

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

    private static CardPalette From(int surface, int raised, int pressed, int ink, int muted, int accent, int onAccent) =>
        new(Rgb(surface), Rgb(raised), Rgb(pressed), Rgb(ink), Rgb(muted), Rgb(accent), Rgb(onAccent));

    private static Color Rgb(int value) => Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
}
