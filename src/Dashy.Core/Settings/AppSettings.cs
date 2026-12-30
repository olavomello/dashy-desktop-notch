using System.Collections.Immutable;
using Dashy.Core.Captions;
using Dashy.Core.Platform;
using Dashy.Core.Prompter;

namespace Dashy.Core.Settings;

public sealed record AppSettings
{
    public const double CenterPosition = 0.5;

    /// <summary>Ctrl+Alt+D.</summary>
    public static readonly Shortcut DefaultShortcut = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, 0x44);

    /// <summary>Null follows the primary monitor.</summary>
    public string? MonitorId { get; init; }

    public Shortcut Shortcut { get; init; } = DefaultShortcut;

    public CardTheme Theme { get; init; }

    /// <summary>False stops the clipboard card from looking at what is copied.</summary>
    public bool KeepsCopies { get; init; } = true;

    public PrompterSettings Prompter { get; init; } = new();

    public CaptionSettings Captions { get; init; } = new();

    /// <summary>Position along the top edge, from 0 to 1, by monitor.</summary>
    public ImmutableDictionary<string, double> Positions { get; init; } = ImmutableDictionary<string, double>.Empty;

    public double GetPosition(string monitorId) => Positions.GetValueOrDefault(monitorId, CenterPosition);

    public AppSettings WithPosition(string monitorId, double position) => this with
    {
        Positions = position == CenterPosition ? Positions.Remove(monitorId) : Positions.SetItem(monitorId, position),
    };

    /// <summary>Replaces values that a hand-edited file could make unusable.</summary>
    internal AppSettings Sanitize() => this with
    {
        Shortcut = Shortcut is { Modifiers: not ShortcutModifiers.None, VirtualKey: > 0 and < 256 } ? Shortcut : DefaultShortcut,
        Theme = Enum.IsDefined(Theme) ? Theme : CardTheme.Classic,
        Prompter = (Prompter ?? new()).Sanitize(),
        Captions = (Captions ?? new()).Sanitize(),
        Positions = (Positions ?? ImmutableDictionary<string, double>.Empty)
            .ToImmutableDictionary(p => p.Key, p => Math.Clamp(p.Value, 0, 1)),
    };
}
