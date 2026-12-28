using System.IO;
using Dashy.App.Hosting;
using Dashy.Core.Platform;
using Dashy.Core.Settings;

namespace Dashy.App.Tests.Hosting;

public sealed class SettingsSessionTests : IDisposable
{
    private static readonly Shortcut Other = new(ShortcutModifiers.Alt, 0x5A);
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly FakeShortcuts _shortcuts = new();
    private readonly FakeStartup _startup = new();
    private readonly SettingsStore _store;
    private readonly SettingsSession _session;

    public SettingsSessionTests()
    {
        _store = new SettingsStore(Path.Combine(_folder, "settings.json"), TimeProvider.System);
        _session = new SettingsSession(new AppSettings(), _store, _shortcuts, _startup, new ErrorLog(LogPath));
    }

    private string LogPath => Path.Combine(_folder, "dashy.log");

    public void Dispose()
    {
        _shortcuts.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Keeps_the_chosen_theme()
    {
        Assert.Null(_session.ChooseTheme(CardTheme.Lavender));

        Assert.Equal(CardTheme.Lavender, _session.Current.Theme);
        Assert.Equal(CardTheme.Lavender, _store.Load().Value.Theme);
    }

    [Fact]
    public void Applies_and_saves_a_change()
    {
        var raised = 0;
        _session.Changed += (_, _) => raised++;

        Assert.Null(_session.ChooseMonitor("m2"));

        Assert.Equal(1, raised);
        Assert.Equal("m2", _store.Load().Value.MonitorId);
    }

    [Fact]
    public void Keeps_the_old_shortcut_when_the_new_one_is_taken()
    {
        _shortcuts.IsTaken = true;

        Assert.Equal(Strings.ShortcutTaken, _session.ChangeShortcut(Other));
        Assert.Equal(AppSettings.DefaultShortcut, _session.Current.Shortcut);
    }

    [Fact]
    public void Refuses_a_shortcut_without_modifiers() =>
        Assert.Equal(Strings.ShortcutNeedsModifier, _session.ChangeShortcut(new(ShortcutModifiers.None, 0x5A)));

    [Fact]
    public void Still_applies_a_change_that_could_not_be_saved()
    {
        _store.Save(new AppSettings());
        using var locked = File.Open(Path.Combine(_folder, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.Equal(Strings.SaveFailed, _session.ChooseMonitor("m2"));
        Assert.Equal("m2", _session.Current.MonitorId);
        Assert.Contains("save settings", File.ReadAllText(LogPath));
    }

    [Fact]
    public void The_log_leaves_out_private_details()
    {
        _startup.Error = new IOException("C:\\Users\\someone\\secret.txt");

        Assert.Equal(Strings.StartupFailed, _session.SetStartup(true));
        Assert.DoesNotContain("someone", File.ReadAllText(LogPath));
    }

    [Fact]
    public void Tells_when_only_Windows_can_turn_the_start_on()
    {
        _startup.Error = new StartupBlockedException();

        Assert.Equal(Strings.StartupBlocked, _session.SetStartup(true));
    }

    private sealed class FakeShortcuts : IGlobalShortcutService
    {
        public event EventHandler? Pressed
        {
            add { }
            remove { }
        }

        public bool IsTaken { get; set; }

        public bool TryRegister(Shortcut shortcut) => !IsTaken;

        public void Unregister()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeStartup : IStartupService
    {
        public Exception? Error { get; set; }

        public bool IsEnabled { get; private set; }

        public void SetEnabled(bool enabled) => IsEnabled = Error is null ? enabled : throw Error;
    }
}
