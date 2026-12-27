using System.IO;
using System.Windows;
using Dashy.App.Hosting;
using Dashy.App.Modules;
using Dashy.App.Panel;
using Dashy.App.Settings;
using Dashy.App.Shell;
using Dashy.Core.Settings;
using Dashy.Windows;

namespace Dashy.App;

public sealed partial class App : Application, IDisposable
{
    /// <summary>Optional folder for settings and the log, instead of the user's application data.</summary>
    private const string DataFolderVariable = "DASHY_DATA_FOLDER";

    private readonly Stack<IDisposable> _resources = new();
    private Mutex? _singleInstance;
    private SettingsWindow? _settingsWindow;

    public void Dispose()
    {
        while (_resources.TryPop(out var resource))
        {
            resource.Dispose();
        }

        _singleInstance?.Dispose();
        _singleInstance = null;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _singleInstance = new Mutex(initiallyOwned: false, @"Local\Dashy.SingleInstance", out var isFirst);
        if (!isFirst)
        {
            Shutdown();
            return;
        }

        Compose();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Dispose();
        base.OnExit(e);
    }

    private static string DataFolder() =>
        Environment.GetEnvironmentVariable(DataFolderVariable) is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dashy");

    private T Own<T>(T resource)
        where T : IDisposable
    {
        _resources.Push(resource);
        return resource;
    }

    private void Compose()
    {
        var folder = DataFolder();
        var log = new ErrorLog(Path.Combine(folder, "dashy.log"));
        DispatcherUnhandledException += (_, e) => log.Write("unhandled", e.Exception);

        var store = new SettingsStore(Path.Combine(folder, "settings.json"), TimeProvider.System);
        var loaded = store.Load();
        var monitors = Own(new MonitorService());
        var coverage = Own(new WindowCoverageService(monitors));
        var shortcuts = Own(new GlobalShortcutService());
        var session = new SettingsSession(loaded.Settings, store, shortcuts, new StartupService(), log);
        IReadOnlyList<INotchModule> modules =
        [
            Own(new MusicModule(Own(new MediaService()), log)),
        ];
        Own(new NotchHost(monitors, coverage, shortcuts, session, modules));
        var tray = Own(new TrayIcon(() => session.IsStartupEnabled));

        tray.SettingsRequested += (_, _) => OpenSettings(session, monitors, modules);
        tray.ExitRequested += (_, _) => Shutdown();
        tray.StartupToggled += (_, _) => WarnIf(tray, session.SetStartup(!session.IsStartupEnabled));
        WarnIf(tray, ProblemWith(loaded.Status));
        if (!shortcuts.TryRegister(loaded.Settings.Shortcut))
        {
            tray.Warn($"{ShortcutText.Format(loaded.Settings.Shortcut)}: {Strings.ShortcutTaken}");
        }
    }

    private static string? ProblemWith(SettingsLoadStatus status) => status switch
    {
        SettingsLoadStatus.SetAside => Strings.SettingsWereInvalid,
        SettingsLoadStatus.Unreadable => Strings.SettingsUnreadable,
        _ => null,
    };

    private static void WarnIf(TrayIcon tray, string? problem)
    {
        if (problem is not null)
        {
            tray.Warn(problem);
        }
    }

    private void OpenSettings(SettingsSession session, MonitorService monitors, IReadOnlyList<INotchModule> modules)
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(session, monitors, [.. modules.Where(m => m.HasFailed).Select(m => m.Name)]);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }
}
