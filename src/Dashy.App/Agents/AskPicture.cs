using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Dashy.Windows;

namespace Dashy.App.Agents;

/// <summary>The picture of a window, ready to show and to send. It lives only in memory.</summary>
/// <param name="Preview">Exactly what is sent.</param>
internal sealed record AskPicture(string Title, byte[] Jpeg, ImageSource Preview)
{
    /// <summary>Agents shrink larger pictures anyway.</summary>
    private const double LongestSide = 1568;
    private const int Quality = 85;
    private const double Dpi = 96;

    /// <summary>May run on any thread.</summary>
    public static AskPicture From(WindowPicture picture)
    {
        BitmapSource image = BitmapSource.Create(picture.Width, picture.Height, Dpi, Dpi, PixelFormats.Bgr32, null, picture.Pixels, picture.Width * 4);
        var scale = LongestSide / Math.Max(picture.Width, picture.Height);
        if (scale < 1)
        {
            image = new TransformedBitmap(image, new ScaleTransform(scale, scale));
        }

        var encoder = new JpegBitmapEncoder { QualityLevel = Quality };
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = new MemoryStream();
        encoder.Save(file);
        file.Position = 0;
        var preview = new BitmapImage();
        preview.BeginInit();
        preview.CacheOption = BitmapCacheOption.OnLoad;
        preview.StreamSource = file;
        preview.EndInit();
        preview.Freeze();
        return new(picture.Title, file.ToArray(), preview);
    }
}
