using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Dashy.App;
using Dashy.App.Captions;
using Dashy.App.Hosting;
using Dashy.App.Shell;
using Dashy.Core.Captions;
using Dashy.Core.Focus;
using Dashy.Core.Prompter;
using Dashy.Core.Settings;
using Dashy.Core.Shelf;
using Dashy.Core.Storage;
using Dashy.Desktop.Hosting;
using Dashy.Desktop.Modules;
using Dashy.Desktop.Panel;
using Dashy.Desktop.Prompter;
using Dashy.Desktop.Settings;
using Dashy.Desktop.Shell;
using Dashy.Desktop.Integration;
using Dashy.Desktop.Sounds;
using Dashy.Speech;

namespace Dashy.Desktop;

internal sealed partial class App : Application
{
    private readonly Stack<IDisposable> _resources = new();
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    private SettingsWindow? _settings;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            desktop.Exit += (_, _) => Release();
            if (SingleInstance.TryTake(DataFolder.Path) is { } instance)
            {
                Own(instance);
                Compose(() => desktop.Shutdown());
            }
            else
            {
                Dispatcher.UIThread.Post(() => desktop.Shutdown());
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string? ProblemWith(LoadStatus status) => status switch
    {
        LoadStatus.SetAside => Strings.SettingsWereInvalid,
        LoadStatus.Unreadable => Strings.SettingsUnreadable,
        _ => null,
    };

    private void Release()
    {
        _updateTimer.Stop();
        while (_resources.TryPop(out var resource))
        {
            resource.Dispose();
        }
    }

    private T Own<T>(T resource)
        where T : IDisposable
    {
        _resources.Push(resource);
        return resource;
    }

    private void Compose(Action exit)
    {
        var folder = DataFolder.Path;
        var time = TimeProvider.System;
        var log = new ErrorLog(Path.Combine(folder, "dashy.log"));
        Dispatcher.UIThread.UnhandledException += (_, e) => log.Write("unhandled", e.Exception);

        var store = new SettingsStore(Path.Combine(folder, "settings.json"), time);
        var loaded = store.Load();
        var session = new SettingsSession(loaded.Value, store, Own(new NoShortcuts()), LoginItem.ForThisSystem(), log);
        FollowTheme(session);
        var window = new NotchWindow();
        var calendar = Own(new CalendarSession(
            new PrivateFile(Path.Combine(folder, "calendar.dat")),
            Own(new CalendarDownloader(new HttpClientHandler { UseCookies = false })),
            GoogleClient.Load() is { } client ? Own(new GoogleApi(client, new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })) : null,
            time,
            log));
        var signIn = Own(new SignInSession(calendar, page => Browser.Open(page, log), log));
        var calendarModule = Own(new CalendarModule(calendar, page => Browser.Open(page, log)));
        var prompter = Own(new PrompterModule(
            DataFileFor<PrompterData>("prompter.json", Strings.Prompter, data => data.Sanitize()), session, CreateListening(time, log), time, log));
        var host = Own(new NotchHost(
            window,
            session,
            [
                Own(new FocusModule(
                    DataFileFor<FocusState>("timer.json", Strings.TimerData, state => state.Sanitize()),
                    DataFileFor<TaskData>("tasks.json", Strings.TaskData, data => data.Sanitize()),
                    new DoneSound(log).Play,
                    time)),
                calendarModule,
                Own(new ShelfModule(DataFileFor<ShelfData>("shelf.json", Strings.Shelf, data => data.Sanitize()))),
                prompter,
            ]));

        var update = PackageInstaller.ForThisSystem() is { } installer ? WatchUpdates(installer, host, log, exit) : null;
        void ShowSettings()
        {
            if (update is { Step: not UpdateStep.None })
            {
                host.Call();
                return;
            }

            OpenSettings(session, window, calendar, signIn);
        }

        signIn.Finished += (_, _) => ShowSettings();
        calendarModule.ConnectRequested += (_, _) => ShowSettings();
        prompter.SettingsRequested += (_, _) => ShowSettings();

        // Not every Linux desktop has a tray, so the notch offers the same menu.
        var actions = new (string, Action)[] { (Strings.OpenSettings, ShowSettings), (Strings.CenterNotch, host.Center), (Strings.Exit, exit) };
        window.SetMenu(actions);
        Own(TrayMenu.Create(actions));
        if (ProblemWith(loaded.Status) is { } problem)
        {
            window.Notify(problem);
        }

        DataFile<T> DataFileFor<T>(string file, string name, Func<T, T> sanitize)
            where T : class, new() =>
            new(new JsonStore<T>(Path.Combine(folder, file), time, sanitize), name, log, window.Notify);
    }

    private ListenSession CreateListening(TimeProvider time, ErrorLog log)
    {
        var models = Own(new SpeechModels(new HttpClientHandler { UseCookies = false }, Path.Combine(Path.GetDirectoryName(UpdateSession.DefaultFolder)!, "Speech")));
        return Own(new ListenSession(models, new ListenParts(OpenReader, settings => SoundListener.ForThisSystem(settings.HearsMicrophone, time)), time, log));

        ISpeechReader OpenReader(CaptionSettings settings) => new WhisperReader(
            models.PathOf(SpeechModel.Of(settings.Model)), models.PathOf(SpeechModel.Voice), settings.LanguageOr(CultureInfo.CurrentUICulture));
    }

    /// <summary>Looks for new versions, and lets nothing else be used while one waits to be installed.</summary>
    private UpdateSession WatchUpdates(IUpdateInstaller installer, NotchHost notch, ErrorLog log, Action exit)
    {
        var update = Own(new UpdateSession(
            Own(new UpdateDownloader(new HttpClientHandler { UseCookies = false })),
            installer,
            typeof(App).Assembly.GetName().Version!,
            UpdateSession.DefaultFolder,
            TimeProvider.System,
            log));
        var card = new UpdateView(update);
        update.Changed += (_, _) => notch.Cover(update.Step == UpdateStep.None ? null : card);
        update.ClosingNeeded += (_, _) => exit();
        _updateTimer.Tick += async (_, _) => await update.CheckIfDueAsync();
        _updateTimer.Start();
        return update;
    }

    private void FollowTheme(SettingsSession session)
    {
        Palette.Apply(session.Current.Theme, Resources);
        session.Changed += (_, _) => Palette.Apply(session.Current.Theme, Resources);
    }

    private void OpenSettings(SettingsSession session, Window owner, CalendarSession calendar, SignInSession signIn)
    {
        if (_settings is null)
        {
            _settings = new SettingsWindow(session, Monitors.Of(owner), calendar, signIn);
            _settings.Closed += (_, _) => _settings = null;
            _settings.Show();
        }

        _settings.Activate();
    }
}
