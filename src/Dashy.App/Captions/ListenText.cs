using System.Globalization;

namespace Dashy.App.Captions;

/// <summary>What the card says about the captions.</summary>
internal static class ListenText
{
    public static string ActionOf(ListenStep step) => step switch
    {
        ListenStep.Asking => Strings.ListenDownload,
        ListenStep.Downloading => Strings.ListenCancel,
        ListenStep.DownloadFailed or ListenStep.CannotHear or ListenStep.CannotRun => Strings.ListenAgain,
        _ => Strings.Listen,
    };

    /// <summary>Null when there is nothing to say.</summary>
    public static string? NoteOf(ListenStep step, int megabytes, double progress, ListenTexts texts) => step switch
    {
        ListenStep.Asking => string.Format(CultureInfo.InvariantCulture, Strings.ListenAsk, megabytes),
        ListenStep.Downloading => string.Format(CultureInfo.InvariantCulture, Strings.ListenProgress, (int)(progress * 100)),
        ListenStep.DownloadFailed => Strings.ListenDownloadFailed,
        ListenStep.CannotRun => texts.CannotRun,
        ListenStep.CannotHear => texts.CannotHear,
        _ => null,
    };

    public static int Megabytes(long bytes) => (int)Math.Ceiling(bytes / 1_000_000.0);
}
