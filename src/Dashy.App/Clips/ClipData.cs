using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Dashy.Core.Calendar;
using Dashy.Core.Clips;

namespace Dashy.App.Clips;

/// <summary>Turns what is on the clipboard into a clip, and a clip into what other apps receive.</summary>
internal static class ClipData
{
    private const string Png = "PNG";
    private const string HistoryChoice = "CanIncludeInClipboardHistory";

    /// <summary>Password managers and others mark with these what no history should keep.</summary>
    private static readonly string[] PrivateFormats = ["ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore"];

    /// <summary>Reads what is there. Null when it is private, too long or of a kind the notch does not show.</summary>
    /// <returns>The work left, which may run away from the UI thread because preparing an image takes long.</returns>
    public static Func<Clip?>? Read(IDataObject data, DateTimeOffset now)
    {
        if (IsPrivate(data))
        {
            return null;
        }

        if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths)
        {
            return () => Clip.FromFiles(paths, now);
        }

        // Office copies come with a picture of the text, so the text goes first.
        if (data.GetDataPresent(DataFormats.UnicodeText) && data.GetData(DataFormats.UnicodeText) is string text && !string.IsNullOrWhiteSpace(text))
        {
            var isKept = text.Length <= ClipHistory.MaxTextLength && GoogleCalendarPage.Identify(text) != GoogleAddress.Secret;
            return isKept ? () => Clip.FromText(text, now) : null;
        }

        return ReadImage(data) is { } prepare
            ? () => prepare() is var png && ClipImage.IsUsable(png) ? Clip.FromImage(png, now) : null
            : null;
    }

    public static DataObject Write(Clip clip)
    {
        var data = new DataObject();
        switch (clip.Kind)
        {
            case ClipKind.Image:
                data.SetImage(ClipImage.Decode(clip.Image));
                data.SetData(Png, new MemoryStream(clip.Image.ToArray()));
                break;
            case ClipKind.Files:
                var paths = new StringCollection();
                paths.AddRange([.. clip.Paths]);
                data.SetFileDropList(paths);
                break;
            default:
                data.SetText(clip.Text);
                break;
        }

        return data;
    }

    private static bool IsPrivate(IDataObject data) =>
        PrivateFormats.Any(f => data.GetDataPresent(f, autoConvert: false))
        || (data.GetDataPresent(HistoryChoice, autoConvert: false) && !IsYes(data.GetData(HistoryChoice, autoConvert: false)));

    /// <summary>The value is a 32-bit number, and zero asks to be left out.</summary>
    private static bool IsYes(object? value) => value is MemoryStream stream && stream.ToArray().Any(b => b != 0);

    private static Func<byte[]>? ReadImage(IDataObject data)
    {
        if (data.GetDataPresent(Png, autoConvert: false) && data.GetData(Png, autoConvert: false) is MemoryStream png)
        {
            return png.ToArray;
        }

        if (!data.GetDataPresent(DataFormats.Bitmap) || data.GetData(DataFormats.Bitmap) is not BitmapSource bitmap)
        {
            return null;
        }

        // Many apps leave the transparency of a bitmap empty, which would make all of it invisible.
        var opaque = new CachedBitmap(new FormatConvertedBitmap(bitmap, PixelFormats.Bgr24, null, 0), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        opaque.Freeze();
        return () => ClipImage.Encode(opaque);
    }
}
