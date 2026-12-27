using Dashy.Core.Clips;

namespace Dashy.Core.Tests.Clips;

public class ClipTests
{
    [Theory]
    [InlineData("hello", ClipKind.Text)]
    [InlineData("see https://example.com", ClipKind.Text)]
    [InlineData("C:\\folder", ClipKind.Text)]
    [InlineData("file:///c:/a.txt", ClipKind.Text)]
    [InlineData(" https://example.com/a?b=1\r\n", ClipKind.Link)]
    [InlineData("#5BE3B0", ClipKind.Color)]
    [InlineData("#fff", ClipKind.Color)]
    [InlineData("#333", ClipKind.Color)]
    [InlineData("#123", ClipKind.Text)]
    [InlineData("#12345", ClipKind.Text)]
    [InlineData("rgb(10, 20, 30)", ClipKind.Color)]
    [InlineData("rgba(10,20,30,0.5)", ClipKind.Color)]
    [InlineData("rgb(10 20 30 / 50%)", ClipKind.Color)]
    [InlineData("rgb(300, 20, 30)", ClipKind.Text)]
    public void Recognizes_what_a_text_is(string text, ClipKind expected)
    {
        var clip = Clip.FromText(text, DateTimeOffset.UnixEpoch);

        Assert.Equal(expected, clip.Kind);
        Assert.Equal(text, clip.Text);
    }

    [Theory]
    [InlineData("#f0a", 255, 0, 170)]
    [InlineData("#0a141eff", 10, 20, 30)]
    [InlineData("RGB(10, 20, 30)", 10, 20, 30)]
    public void Reads_a_color(string text, byte red, byte green, byte blue)
    {
        Assert.True(ClipColor.TryParse(text, out var color));
        Assert.Equal(new ClipColor(red, green, blue), color);
    }

    [Fact]
    public void Knows_which_ink_reads_on_a_color()
    {
        Assert.True(new ClipColor(255, 255, 255).IsLight);
        Assert.False(new ClipColor(0, 0, 160).IsLight);
    }

    [Fact]
    public void Keeps_every_file()
    {
        var clip = Clip.FromFiles([@"C:\a.txt", @"C:\b.txt"], DateTimeOffset.UnixEpoch);

        Assert.Equal([@"C:\a.txt", @"C:\b.txt"], clip.Paths);
        Assert.Empty(Clip.FromText("a", DateTimeOffset.UnixEpoch).Paths);
    }
}
