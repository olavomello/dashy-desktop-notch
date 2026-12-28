using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Dashy.App.Hosting;
using Dashy.App.Settings;
using Dashy.Core.Platform;
using Dashy.Core.Settings;

namespace Dashy.App.Tests.Settings;

public sealed class SettingsWindowTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Opens_with_the_version_and_leads_to_who_made_it()
    {
        Uri? opened = null;
        Exception? error = null;
        var thread = new Thread(() => error = Record.Exception(() => opened = OpenAuthor()));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
        Assert.Equal("https://www.linkedin.com/in/olavo-mello/", opened?.AbsoluteUri);
    }

    private Uri? OpenAuthor()
    {
        Uri? opened = null;
        var log = new ErrorLog(Path.Combine(_folder, "log"));
        var session = new SettingsSession(new AppSettings(), new SettingsStore(Path.Combine(_folder, "settings.json"), TimeProvider.System), new NoShortcuts(), new NoStartup(), log);
        using var downloader = new CalendarDownloader(new HttpClientHandler());
        using var calendar = new CalendarSession(new NoSecrets(), downloader, null, TimeProvider.System, log);
        using var signIn = new SignInSession(calendar, _ => false, log);
        var window = new SettingsWindow(
            session,
            new NoMonitors(),
            calendar,
            signIn,
            [],
            page =>
            {
                opened = page;
                return true;
            },
            []);
        Assert.Matches(@"^Dashy \d+\.\d+\.\d+$", ((TextBlock)window.FindName("VersionText")).Text);
        ((Hyperlink)window.FindName("AuthorLink")).DoClick();
        window.Close();
        return opened;
    }

    private sealed class NoSecrets : ISecretStore
    {
        public string? Load() => null;

        public void Save(string? secret)
        {
        }
    }

    private sealed class NoStartup : IStartupService
    {
        public bool IsEnabled => false;

        public void SetEnabled(bool enabled)
        {
        }
    }

    private sealed class NoShortcuts : IGlobalShortcutService
    {
        public event EventHandler? Pressed
        {
            add { }
            remove { }
        }

        public bool TryRegister(Shortcut shortcut) => true;

        public void Unregister()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class NoMonitors : IMonitorService
    {
        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public IReadOnlyList<MonitorInfo> Monitors => [];
    }
}
