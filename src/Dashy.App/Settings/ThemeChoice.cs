using System.Windows.Media;
using Dashy.App.Themes;
using Dashy.Core.Settings;

namespace Dashy.App.Settings;

/// <summary>One theme as shown in the settings.</summary>
internal sealed record ThemeChoice(CardTheme Theme)
{
    private readonly CardPalette _palette = CardPalette.Of(Theme);

    /// <summary>The names are plain English words, so they are shown as they are.</summary>
    public string Name { get; } = Theme.ToString();

    public Brush Surface => CardPalette.Brush(_palette.Surface);

    public Brush Ink => CardPalette.Brush(_palette.Ink);

    public Brush Accent => CardPalette.Brush(_palette.Accent);
}
