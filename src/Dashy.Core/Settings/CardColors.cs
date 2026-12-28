namespace Dashy.Core.Settings;

/// <summary>The colors of one theme, as 0xRRGGBB. Each interface turns them into its own.</summary>
/// <param name="Surface">Behind everything.</param>
/// <param name="Raised">Cards, fields and buttons.</param>
/// <param name="Pressed">What is under the pointer, and empty bars.</param>
/// <param name="Ink">Main text.</param>
/// <param name="Muted">Text that matters less.</param>
/// <param name="Accent">What stands out.</param>
/// <param name="OnAccent">Text over the accent.</param>
public sealed record CardColors(int Surface, int Raised, int Pressed, int Ink, int Muted, int Accent, int OnAccent)
{
    private static readonly Dictionary<CardTheme, CardColors> Themes = new()
    {
        [CardTheme.Classic] = new(0x000000, 0x262626, 0x3A3A3A, 0xFFFFFF, 0xA8A8A8, 0x5BE3B0, 0x000000),
        [CardTheme.Lavender] = new(0xE6DFF7, 0xD5CAF0, 0xC5B8E8, 0x2A2140, 0x483C62, 0x5B3FA8, 0xFFFFFF),
        [CardTheme.Olive] = new(0x2B2E17, 0x3B3F22, 0x4B5030, 0xF5F4E4, 0xC4C5A4, 0xC9D66B, 0x1E200E),
        [CardTheme.Ocean] = new(0x0B2536, 0x15374D, 0x204A65, 0xEAF6FF, 0xA6C6DA, 0x4FC3F7, 0x05202F),
        [CardTheme.Forest] = new(0x10261C, 0x1B3A2C, 0x284D3C, 0xEDF7F0, 0xA6C6B5, 0x7BD88F, 0x0A1E14),
        [CardTheme.Plum] = new(0x2C1230, 0x421F47, 0x562D5C, 0xFBEFFC, 0xD0AED4, 0xF08BD8, 0x2A0F2D),
        [CardTheme.Terracotta] = new(0x3A1A12, 0x52291E, 0x68382A, 0xFFF1EA, 0xE2BBAB, 0xFF9B73, 0x2E120B),
        [CardTheme.Mocha] = new(0x2A1F1A, 0x3C2E27, 0x4F3D34, 0xF8EFE7, 0xCBB6A8, 0xE0B084, 0x241A15),
        [CardTheme.Rose] = new(0xF9DFE3, 0xF1CBD2, 0xE8B9C2, 0x40161F, 0x6E3A46, 0xA02345, 0xFFFFFF),
        [CardTheme.Sand] = new(0xF1E7D3, 0xE4D6BB, 0xD6C5A3, 0x33291A, 0x584A30, 0x82450F, 0xFFFFFF),
    };

    public static CardColors Of(CardTheme theme) => Themes[theme];
}
