using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dashy.App.Shell;

/// <summary>
/// The icon Explorer shows for an existing file. It asks for the icon only, never a preview, so the content of
/// the file is not parsed here. It may take long on a network path, so keep it away from the UI thread.
/// </summary>
internal static class FileIcon
{
    private const int Pixels = 64;
    private const int IconOnly = 0x4;

    public static ImageSource? Of(string path)
    {
        var id = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(path, 0, in id, out var factory) != 0)
        {
            return null;
        }

        nint bitmap = 0;
        try
        {
            if (factory.GetImage(new NativeSize { Width = Pixels, Height = Pixels }, IconOnly, out bitmap) != 0)
            {
                return null;
            }

            return WithTransparency(Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
        }
        catch (Exception e) when (e is COMException or ArgumentException)
        {
            return null;
        }
        finally
        {
            Marshal.ReleaseComObject(factory);
            if (bitmap != 0)
            {
                DeleteObject(bitmap);
            }
        }
    }

    /// <summary>WPF reads these images as opaque, although they carry transparency.</summary>
    private static BitmapSource WithTransparency(BitmapSource source)
    {
        var stride = source.PixelWidth * 4;
        var pixels = new byte[stride * source.PixelHeight];
        new FormatConvertedBitmap(source, PixelFormats.Bgr32, null, 0).CopyPixels(pixels, stride, 0);
        var image = BitmapSource.Create(source.PixelWidth, source.PixelHeight, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        image.Freeze();
        return image;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHCreateItemFromParsingName(
        string path, nint context, in Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint handle);

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(NativeSize size, int flags, out nint bitmap);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize
    {
        public int Width;
        public int Height;
    }
}
