using Microsoft.Win32;

namespace Dashy.Windows.Tests;

/// <summary>Uses a throwaway key. The real startup key is never touched.</summary>
public sealed class StartupServiceTests : IDisposable
{
    private const string Command = "\"C:\\Program Files\\Dashy\\Dashy.exe\"";

    private readonly string _keyPath = $@"Software\DashyTests-{Guid.NewGuid():N}";

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);

    [Fact]
    public void Is_off_by_default_and_reading_creates_nothing()
    {
        var service = new StartupService(_keyPath, Command);

        Assert.False(service.IsEnabled);
        service.SetEnabled(false);

        using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
        Assert.Null(key);
    }

    [Fact]
    public void Can_be_turned_on_and_off()
    {
        var service = new StartupService(_keyPath, Command);

        service.SetEnabled(true);
        Assert.True(service.IsEnabled);
        using (var key = Registry.CurrentUser.OpenSubKey(_keyPath))
        {
            Assert.Equal(Command, key?.GetValue(StartupService.ValueName));
        }

        service.SetEnabled(false);
        Assert.False(service.IsEnabled);
    }

    [Fact]
    public void An_entry_for_another_copy_counts_as_off_and_is_replaced()
    {
        new StartupService(_keyPath, "\"D:\\Old\\Dashy.exe\"").SetEnabled(true);
        var service = new StartupService(_keyPath, Command);
        Assert.False(service.IsEnabled);

        service.SetEnabled(true);

        Assert.True(service.IsEnabled);
    }

    [Fact]
    public void The_command_is_quoted() => Assert.Equal("\"C:\\My Apps\\a.exe\"", StartupService.BuildCommand(@"C:\My Apps\a.exe"));

    [Fact]
    public void An_unknown_path_is_an_error() =>
        Assert.Throws<InvalidOperationException>(() => StartupService.BuildCommand(null));
}
