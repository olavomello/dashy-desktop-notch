using System.Collections.Immutable;
using Dashy.Core.Platform;
using Dashy.Core.Settings;

namespace Dashy.Core.Tests.Settings;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly string _path;
    private readonly SettingsStore _store;

    public SettingsStoreTests()
    {
        _path = Path.Combine(_folder, "app", "settings.json");
        _store = new SettingsStore(_path, new ManualTime());
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void WriteRaw(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, content);
    }

    [Fact]
    public void Starts_with_defaults_on_first_run()
    {
        var result = _store.Load();

        Assert.Equal(SettingsLoadStatus.Missing, result.Status);
        Assert.Equal(AppSettings.DefaultShortcut, result.Settings.Shortcut);
        Assert.Equal(0.5, result.Settings.GetPosition("any"));
    }

    [Fact]
    public void Keeps_what_was_saved()
    {
        var shortcut = new Shortcut(ShortcutModifiers.Windows | ShortcutModifiers.Shift, 0x4E);
        _store.Save(new AppSettings
        {
            MonitorId = "m1",
            Shortcut = shortcut,
            Positions = ImmutableDictionary<string, double>.Empty.Add("m1", 0.25),
        });

        var result = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, result.Status);
        Assert.Equal("m1", result.Settings.MonitorId);
        Assert.Equal(shortcut, result.Settings.Shortcut);
        Assert.Equal(0.25, result.Settings.GetPosition("m1"));
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("")]
    public void Sets_invalid_content_aside(string content)
    {
        WriteRaw(content);

        Assert.Equal(SettingsLoadStatus.SetAside, _store.Load().Status);
        Assert.False(File.Exists(_path));
        var kept = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(_path)!, "*.invalid-*"));
        Assert.Equal(content, File.ReadAllText(kept));
    }

    [Fact]
    public void Repairs_unusable_values()
    {
        WriteRaw("""{ "Shortcut": { "Modifiers": 0, "VirtualKey": 68 }, "Positions": { "m1": 7 } }""");

        var settings = _store.Load().Settings;

        Assert.Equal(AppSettings.DefaultShortcut, settings.Shortcut);
        Assert.Equal(1, settings.GetPosition("m1"));
    }

    [Fact]
    public void Repairs_null_values()
    {
        WriteRaw("""{ "Shortcut": null, "Positions": null }""");

        var settings = _store.Load().Settings;

        Assert.Equal(AppSettings.DefaultShortcut, settings.Shortcut);
        Assert.Empty(settings.Positions);
    }

    [Fact]
    public void Leaves_a_locked_file_alone()
    {
        WriteRaw("{}");
        using (File.Open(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(SettingsLoadStatus.Unreadable, _store.Load().Status);
        }

        Assert.Equal("{}", File.ReadAllText(_path));
    }

    [Fact]
    public void A_failed_save_keeps_the_previous_version()
    {
        _store.Save(new AppSettings { MonitorId = "old" });
        using (File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.ThrowsAny<Exception>(() => _store.Save(new AppSettings { MonitorId = "new" }));
        }

        Assert.Equal("old", _store.Load().Settings.MonitorId);
        Assert.False(File.Exists(_path + ".tmp"));
    }
}
