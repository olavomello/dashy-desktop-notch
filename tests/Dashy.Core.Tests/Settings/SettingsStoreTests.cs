using System.Collections.Immutable;
using Dashy.Core.Platform;
using Dashy.Core.Settings;
using Dashy.Core.Storage;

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

        Assert.Equal(LoadStatus.Missing, result.Status);
        Assert.Equal(AppSettings.DefaultShortcut, result.Value.Shortcut);
        Assert.Equal(0.5, result.Value.GetPosition("any"));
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

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal("m1", result.Value.MonitorId);
        Assert.Equal(shortcut, result.Value.Shortcut);
        Assert.Equal(0.25, result.Value.GetPosition("m1"));
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("")]
    public void Sets_invalid_content_aside(string content)
    {
        WriteRaw(content);

        Assert.Equal(LoadStatus.SetAside, _store.Load().Status);
        Assert.False(File.Exists(_path));
        var kept = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(_path)!, "*.invalid-*"));
        Assert.Equal(content, File.ReadAllText(kept));
    }

    [Fact]
    public void Repairs_unusable_values()
    {
        WriteRaw("""{ "Shortcut": { "Modifiers": 0, "VirtualKey": 68 }, "Positions": { "m1": 7 } }""");

        var settings = _store.Load().Value;

        Assert.Equal(AppSettings.DefaultShortcut, settings.Shortcut);
        Assert.Equal(1, settings.GetPosition("m1"));
    }

    [Fact]
    public void Keeps_the_theme()
    {
        _store.Save(new AppSettings { Theme = CardTheme.Olive });

        Assert.Equal(CardTheme.Olive, _store.Load().Value.Theme);
    }

    [Fact]
    public void An_unknown_theme_becomes_the_first_one()
    {
        WriteRaw("""{ "Theme": 99 }""");

        Assert.Equal(CardTheme.Classic, _store.Load().Value.Theme);
    }

    [Fact]
    public void Repairs_null_values()
    {
        WriteRaw("""{ "Shortcut": null, "Positions": null }""");

        var settings = _store.Load().Value;

        Assert.Equal(AppSettings.DefaultShortcut, settings.Shortcut);
        Assert.Empty(settings.Positions);
    }

    [Fact]
    public void Leaves_a_locked_file_alone()
    {
        WriteRaw("{}");
        using (File.Open(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(LoadStatus.Unreadable, _store.Load().Status);
        }

        Assert.Equal("{}", File.ReadAllText(_path));
    }

    [Fact]
    public void A_failed_save_keeps_the_previous_version()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows keeps an open file from being replaced.");
        _store.Save(new AppSettings { MonitorId = "old" });
        using (File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.ThrowsAny<Exception>(() => _store.Save(new AppSettings { MonitorId = "new" }));
        }

        Assert.Equal("old", _store.Load().Value.MonitorId);
        Assert.False(File.Exists(_path + ".tmp"));
    }
}
