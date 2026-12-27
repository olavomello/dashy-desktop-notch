using System.Windows;
using System.Windows.Media;
using Dashy.App.Themes;
using Dashy.Core.Settings;

namespace Dashy.App.Tests.Themes;

public class CardPaletteTests
{
    /// <summary>Least contrast that the accessibility guidelines ask for between text and what is behind it.</summary>
    private const double Readable = 4.5;

    public static TheoryData<CardTheme> Themes => [.. Enum.GetValues<CardTheme>()];

    [Theory]
    [MemberData(nameof(Themes))]
    public void Every_theme_can_be_read(CardTheme theme)
    {
        var palette = CardPalette.Of(theme);

        foreach (var back in new[] { palette.Surface, palette.Raised, palette.Pressed })
        {
            Assert.True(Contrast(palette.Ink, back) >= Readable, $"Ink on {back}");
            Assert.True(Contrast(palette.Muted, back) >= Readable, $"Muted on {back}: {Contrast(palette.Muted, back):0.00}");
        }

        Assert.True(Contrast(palette.Accent, palette.Surface) >= Readable, "Accent on the surface");
        Assert.True(Contrast(palette.OnAccent, palette.Accent) >= Readable, "Text on the accent");
    }

    [Fact]
    public void There_are_ten_different_themes() =>
        Assert.Equal(10, Enum.GetValues<CardTheme>().Select(CardPalette.Of).Distinct().Count());

    [Fact]
    public void Changes_every_color()
    {
        var resources = new ResourceDictionary();

        CardPalette.Of(CardTheme.Olive).ApplyTo(resources);

        Assert.Equal(7, resources.Count);
        Assert.Equal(CardPalette.Of(CardTheme.Olive).Accent, ((SolidColorBrush)resources["Accent"]).Color);
    }

    private static double Contrast(Color a, Color b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    private static double Luminance(Color color) => (0.2126 * color.ScR) + (0.7152 * color.ScG) + (0.0722 * color.ScB);
}
