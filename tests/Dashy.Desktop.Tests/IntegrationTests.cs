using System.Xml.Linq;
using Dashy.Desktop.Integration;

namespace Dashy.Desktop.Tests;

public sealed class IntegrationTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Only_one_copy_uses_the_folder()
    {
        using (var first = SingleInstance.TryTake(_folder))
        {
            Assert.NotNull(first);
            Assert.Null(SingleInstance.TryTake(_folder));
        }

        using var next = SingleInstance.TryTake(_folder);
        Assert.NotNull(next);
    }

    [Fact]
    public void Keeps_replaces_and_forgets_a_secret()
    {
        var file = new PrivateFile(Path.Combine(_folder, "data", "secret.dat"));

        Assert.Null(file.Load());
        file.Save("first");
        file.Save("second");
        Assert.Equal("second", file.Load());
        file.Save(null);
        Assert.Null(file.Load());
        Assert.Empty(Directory.GetFiles(Path.Combine(_folder, "data")));
    }

    [Fact]
    public void Only_the_user_can_open_the_secret()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no such permissions.");
        var path = Path.Combine(_folder, "secret.dat");

        new PrivateFile(path).Save("secret");

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, OperatingSystem.IsWindows() ? default : File.GetUnixFileMode(path));
    }

    [Fact]
    public void Turns_opening_at_login_on_and_off()
    {
        var path = Path.Combine(_folder, "autostart", "dashy.desktop");
        var item = new LoginItem(path, "content");

        Assert.False(item.IsEnabled);
        item.SetEnabled(true);
        Assert.True(item.IsEnabled);
        Assert.False(new LoginItem(path, "another place").IsEnabled);
        item.SetEnabled(false);
        Assert.False(item.IsEnabled);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void The_mac_file_is_valid_for_any_path()
    {
        var document = XDocument.Parse(LoginItem.LaunchAgent("/Users/a&b/<Apps>/Dashy"));

        Assert.Equal("/Users/a&b/<Apps>/Dashy", document.Descendants("array").Single().Value);
    }

    [Theory]
    [InlineData("/home/ana/dashy/Dashy", "Exec=\"/home/ana/dashy/Dashy\"")]
    [InlineData("/home/ana maria/100%/Dashy", "Exec=\"/home/ana maria/100%%/Dashy\"")]
    [InlineData("/home/a$b/Dashy", "Exec=\"/home/a\\\\$b/Dashy\"")]
    public void The_linux_file_escapes_the_path(string program, string expected) =>
        Assert.Contains(expected, LoginItem.DesktopEntry(program).Split('\n', '\r'));
}
