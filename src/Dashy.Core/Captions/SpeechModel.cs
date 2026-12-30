namespace Dashy.Core.Captions;

public enum SpeechModelKind
{
    /// <summary>Follows a meeting on most computers.</summary>
    Fast,

    /// <summary>Makes fewer mistakes, on a powerful computer.</summary>
    Accurate,
}

/// <summary>A file that turns sound into text, downloaded once. The address names an exact version, and the hash its content.</summary>
public sealed record SpeechModel(string FileName, Uri Address, long Size, string Sha256)
{
    private const string Whisper = "https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/";

    /// <summary>Tells speech from other sounds.</summary>
    public static readonly SpeechModel Voice = new(
        "ggml-silero-v5.1.2.bin",
        new("https://huggingface.co/ggml-org/whisper-vad/resolve/9ffd54a1e1ee413ddf265af9913beaf518d1639b/ggml-silero-v5.1.2.bin"),
        885_098,
        "29940d98d42b91fbd05ce489f3ecf7c72f0a42f027e4875919a28fb4c04ea2cf");

    private static readonly SpeechModel Fast = new(
        "ggml-base-q5_1.bin", new(Whisper + "ggml-base-q5_1.bin"), 59_707_625, "422f1ae452ade6f30a004d7e5c6a43195e4433bc370bf23fac9cc591f01a8898");

    private static readonly SpeechModel Accurate = new(
        "ggml-small-q5_1.bin", new(Whisper + "ggml-small-q5_1.bin"), 190_085_487, "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb");

    public static SpeechModel Of(SpeechModelKind kind) => kind == SpeechModelKind.Accurate ? Accurate : Fast;
}
