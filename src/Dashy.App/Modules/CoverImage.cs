using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dashy.App.Modules;

internal static class CoverImage
{
    /// <summary>Decodes a cover at a small size. Other apps provide it, so anything unreadable becomes null.</summary>
    public static ImageSource? Decode(byte[]? bytes)
    {
        if (bytes is null)
        {
            return null;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 256;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or FormatException or ArgumentException
            or InvalidOperationException or OverflowException or COMException)
        {
            return null;
        }
    }
}
