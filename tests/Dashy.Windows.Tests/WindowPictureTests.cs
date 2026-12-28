using Dashy.Core.Platform;

namespace Dashy.Windows.Tests;

public class WindowPictureTests
{
    [Fact]
    public void A_window_that_is_gone_has_no_picture() => Assert.Null(WindowPicture.Take(0, new ScreenRect(0, 0, 100, 100)));
}
