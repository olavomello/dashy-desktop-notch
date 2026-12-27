using Dashy.App.Modules;

namespace Dashy.App.Tests.Modules;

public class CoverImageTests
{
    private const string OnePixelPng =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    [Fact]
    public void Reads_an_image() => Assert.NotNull(CoverImage.Decode(Convert.FromBase64String(OnePixelPng)));

    [Fact]
    public void Ignores_what_is_not_an_image()
    {
        Assert.Null(CoverImage.Decode(null));
        Assert.Null(CoverImage.Decode([]));
        Assert.Null(CoverImage.Decode([1, 2, 3, 4]));
        Assert.Null(CoverImage.Decode(Convert.FromBase64String(OnePixelPng)[..30]));
    }
}
