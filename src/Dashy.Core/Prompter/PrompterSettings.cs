namespace Dashy.Core.Prompter;

/// <summary>How the teleprompter shows a script.</summary>
public sealed record PrompterSettings
{
    public const int SlowestPace = 60;
    public const int FastestPace = 300;
    public const int PaceStep = 10;
    public const int SmallestText = 16;
    public const int LargestText = 40;
    public const int FewestLines = 2;
    public const int MostLines = 6;
    public const int LongestCountdown = 10;

    /// <summary>In words per minute.</summary>
    public int Pace { get; init; } = 130;

    public int TextSize { get; init; } = 22;

    public int Lines { get; init; } = 4;

    public bool IsCentered { get; init; } = true;

    /// <summary>Marks the word to say now.</summary>
    public bool MarksWord { get; init; } = true;

    /// <summary>For the glass of a real teleprompter, which reflects the screen.</summary>
    public bool IsMirrored { get; init; }

    /// <summary>In seconds, before the text starts to move.</summary>
    public int Countdown { get; init; } = 3;

    /// <summary>Only the user sees the text, and not who watches the shared screen.</summary>
    public bool IsPrivate { get; init; } = true;

    /// <summary>Brings every value to something that can be shown.</summary>
    public PrompterSettings Sanitize() => this with
    {
        Pace = Math.Clamp(Pace, SlowestPace, FastestPace),
        TextSize = Math.Clamp(TextSize, SmallestText, LargestText),
        Lines = Math.Clamp(Lines, FewestLines, MostLines),
        Countdown = Math.Clamp(Countdown, 0, LongestCountdown),
    };
}
