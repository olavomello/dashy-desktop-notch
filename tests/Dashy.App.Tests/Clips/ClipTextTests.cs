using Dashy.App.Clips;
using Dashy.Core.Clips;

namespace Dashy.App.Tests.Clips;

public class ClipTextTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("  a\nb ", "a\nb", "")]
    [InlineData("https://www.example.com/docs/my%20page?q=1#top", "example.com", "docs/my page?q=1#top")]
    [InlineData("https://example.com", "example.com", "")]
    [InlineData("#5BE3B0", "#5BE3B0", "")]
    public void Describes_a_text(string text, string title, string detail)
    {
        var clip = Clip.FromText(text, Now);

        Assert.Equal(title, ClipText.TitleOf(clip));
        Assert.Equal(detail, ClipText.DetailOf(clip));
    }

    [Fact]
    public void Describes_files_by_name()
    {
        var clip = Clip.FromFiles([@"C:\folder\report.pdf", @"C:\b.txt", @"C:\c.txt"], Now);

        Assert.Equal("report.pdf", ClipText.TitleOf(clip));
        Assert.Equal("+2 more", ClipText.DetailOf(clip));
        Assert.Equal(@"D:\", ClipText.TitleOf(Clip.FromFiles([@"D:\"], Now)));
    }

    [Theory]
    [InlineData(0.5, "just now")]
    [InlineData(5, "5 min ago")]
    [InlineData(150, "2 h ago")]
    [InlineData(3000, "2 d ago")]
    public void Says_how_long_ago(double minutes, string expected) =>
        Assert.Equal(expected, ClipText.AgeOf(Now.AddMinutes(-minutes), Now));
}
