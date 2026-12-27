using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace Dashy.App.Clips;

/// <summary>Reads and writes the pictures of the clipboard. Everything here may run away from the UI thread.</summary>
internal static class ClipImage
{
    private const long MostPixels = 100_000_000;

    /// <summary>Twice the height of a card, for sharp screens.</summary>
    private const int ThumbnailHeight = 248;

    public static byte[] Encode(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>False for something that is not a picture, or is too large to show.</summary>
    public static bool IsUsable(byte[] png)
    {
        try
        {
            var (width, height) = SizeOf(png);
            return (long)width * height <= MostPixels;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException or ExternalException or OverflowException)
        {
            return false;
        }
    }

    public static (int Width, int Height) SizeOf(ReadOnlyMemory<byte> png)
    {
        using var stream = Open(png);
        var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        return (frame.PixelWidth, frame.PixelHeight);
    }

    public static BitmapSource Decode(ReadOnlyMemory<byte> png) => Load(png, null);

    public static BitmapSource Thumbnail(ReadOnlyMemory<byte> png) =>
        Load(png, SizeOf(png).Height > ThumbnailHeight ? ThumbnailHeight : null);

    private static BitmapImage Load(ReadOnlyMemory<byte> png, int? height)
    {
        using var stream = Open(png);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.DecodePixelHeight = height ?? 0;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private static MemoryStream Open(ReadOnlyMemory<byte> png) =>
        MemoryMarshal.TryGetArray(png, out var part) ? new(part.Array!, part.Offset, part.Count, writable: false) : new(png.ToArray(), writable: false);
}
