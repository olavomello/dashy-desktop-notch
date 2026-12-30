using System.Globalization;

namespace Dashy.Core.Captions;

/// <summary>How captions are made of what is said.</summary>
public sealed record CaptionSettings
{
    /// <summary>What is spoken. Null is the language of the computer.</summary>
    public string? Language { get; init; }

    public SpeechModelKind Model { get; init; }

    /// <summary>Also hears the user, besides the sound of the computer.</summary>
    public bool HearsMicrophone { get; init; }

    public string LanguageOr(CultureInfo computer)
    {
        var code = Language ?? computer.TwoLetterISOLanguageName;
        return SpeechLanguage.All.Any(l => l.Code == code) ? code : SpeechLanguage.English;
    }

    /// <summary>Brings every value to something that can be used.</summary>
    public CaptionSettings Sanitize() => this with
    {
        Language = SpeechLanguage.All.Any(l => l.Code == Language) ? Language : null,
        Model = Enum.IsDefined(Model) ? Model : SpeechModelKind.Fast,
    };
}
