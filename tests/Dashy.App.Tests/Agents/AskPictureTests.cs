using System.Windows.Media.Imaging;
using Dashy.App.Agents;
using Dashy.Core.Agents;
using Dashy.Windows;

namespace Dashy.App.Tests.Agents;

public class AskPictureTests
{
    [Theory]
    [InlineData(3136, 1000, 1568, 500)]
    [InlineData(200, 100, 200, 100)]
    public void Shrinks_only_what_is_too_large(int width, int height, int expectedWidth, int expectedHeight)
    {
        var picture = AskPicture.From(new WindowPicture("Notes", width, height, new byte[width * height * 4]));

        var preview = Assert.IsAssignableFrom<BitmapSource>(picture.Preview);
        Assert.Equal((expectedWidth, expectedHeight), (preview.PixelWidth, preview.PixelHeight));
        Assert.Equal([0xFF, 0xD8, 0xFF], picture.Jpeg[..3]);
        Assert.True(preview.IsFrozen);
    }

    [Fact]
    public void Offers_only_installed_agents_and_always_the_sites()
    {
        var targets = AskTarget.All(a => a == AgentKind.Codex);

        Assert.Equal(["Codex", "ChatGPT", "Gemini"], targets.Select(t => t.Name));
        Assert.All(targets, t => Assert.True(t.Agent is null != t.Site is null));
    }
}
