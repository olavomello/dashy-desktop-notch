namespace Dashy.Core.Captions;

/// <summary>A language that can be captioned, by its name in English.</summary>
public sealed record SpeechLanguage(string Code, string Name)
{
    public const string English = "en";

    public static readonly IReadOnlyList<SpeechLanguage> All =
    [
        new("ar", "Arabic"),
        new("zh", "Chinese"),
        new("nl", "Dutch"),
        new(English, "English"),
        new("fr", "French"),
        new("de", "German"),
        new("hi", "Hindi"),
        new("it", "Italian"),
        new("ja", "Japanese"),
        new("ko", "Korean"),
        new("pl", "Polish"),
        new("pt", "Portuguese"),
        new("ru", "Russian"),
        new("es", "Spanish"),
        new("tr", "Turkish"),
        new("uk", "Ukrainian"),
    ];
}
