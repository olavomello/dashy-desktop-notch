using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Dashy.App.Clips;
using Dashy.Core.Clips;

namespace Dashy.App.Tests.Clips;

public class ClipDataTests
{
    [Fact]
    public void Reads_a_text()
    {
        Assert.Equal("hello", Read(new DataObject(DataFormats.UnicodeText, "hello"))?.Text);
        Assert.Null(Read(new DataObject(DataFormats.UnicodeText, " \n")));
        Assert.Null(Read(new DataObject(DataFormats.UnicodeText, new string('a', ClipHistory.MaxTextLength + 1))));
    }

    [Theory]
    [InlineData("ExcludeClipboardContentFromMonitorProcessing", 1, false)]
    [InlineData("Clipboard Viewer Ignore", 1, false)]
    [InlineData("CanIncludeInClipboardHistory", 0, false)]
    [InlineData("CanIncludeInClipboardHistory", 1, true)]
    public void Leaves_out_what_is_marked_as_private(string format, byte value, bool isKept)
    {
        var data = new DataObject(DataFormats.UnicodeText, "password");
        data.SetData(format, new MemoryStream([value, 0, 0, 0]));

        Assert.Equal(isKept, Read(data) is not null);
    }

    [Fact]
    public void Leaves_out_the_secret_address_of_a_calendar() =>
        Assert.Null(Read(new DataObject(DataFormats.UnicodeText, "https://calendar.google.com/calendar/ical/a%40b.com/private-abc/basic.ics")));

    [Fact]
    public void Reads_files_and_gives_them_back()
    {
        var clip = Read(new DataObject(DataFormats.FileDrop, new[] { @"C:\a.txt", @"C:\b.txt" }));

        Assert.Equal(ClipKind.Files, clip?.Kind);
        Assert.Equal([@"C:\a.txt", @"C:\b.txt"], ClipData.Write(clip!).GetFileDropList().Cast<string>());
    }

    [Fact]
    public void Reads_an_image_and_gives_it_back()
    {
        var data = new DataObject();
        data.SetImage(BitmapSource.Create(4, 2, 96, 96, PixelFormats.Bgra32, null, new byte[32], 16));

        var clip = Read(data);

        Assert.Equal(ClipKind.Image, clip?.Kind);
        Assert.Equal((4, 2), ClipImage.SizeOf(clip!.Image));
        Assert.Equal(4, ClipData.Write(clip).GetImage()?.PixelWidth);
    }

    [Fact]
    public void Leaves_out_a_damaged_image() =>
        Assert.Null(Read(new DataObject("PNG", new MemoryStream([1, 2, 3]))));

    private static Clip? Read(DataObject data) => ClipData.Read(data, DateTimeOffset.UnixEpoch)?.Invoke();
}
