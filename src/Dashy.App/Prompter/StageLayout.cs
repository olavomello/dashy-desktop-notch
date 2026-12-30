using System.Globalization;
using Dashy.Core.Prompter;

namespace Dashy.App.Prompter;

/// <summary>How large the notch gets while the user reads from it, at 100% scaling.</summary>
internal static class StageLayout
{
    /// <summary>Height of a line for each point of the letters.</summary>
    public const double LineRatio = 1.4;

    /// <summary>What the script and the captions have around the lines.</summary>
    private const double ScriptFrame = 63;
    private const double CaptionFrame = 58;

    public static double WidthFor(PrompterSettings settings) => Math.Clamp(440 + (settings.TextSize * 12), 640, 800);

    public static double ScriptHeightFor(PrompterSettings settings) => LinesOf(settings) + ScriptFrame;

    public static double CaptionHeightFor(PrompterSettings settings) => LinesOf(settings) + CaptionFrame;

    public static string Clock(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds.ToString("00", CultureInfo.InvariantCulture)}";

    private static double LinesOf(PrompterSettings settings) => Math.Ceiling(settings.Lines * settings.TextSize * LineRatio);
}
