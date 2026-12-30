using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using Dashy.App.Agents;
using Dashy.App.Captions;
using Dashy.App.Clips;
using Dashy.App.Hosting;
using Dashy.App.Modules;
using Dashy.App.Panel;
using Dashy.App.Prompter;
using Dashy.App.Settings;
using Dashy.App.Shell;
using Dashy.App.Spotify;
using Dashy.App.Themes;
using Dashy.Core.Captions;
using Dashy.Core.Clips;
using Dashy.Core.Media;
using Dashy.Core.Focus;
using Dashy.Core.Prompter;
using Dashy.Core.Settings;
using Dashy.Core.Shelf;
using Dashy.Core.Storage;
using Dashy.Speech;
using Dashy.Windows;
using Dashy.Windows.Agents;
using Dashy.Windows.Audio;

namespace Dashy.App;

public sealed partial class App : Application, IDisposable
{
    /// <summary>What the uninstaller asks for, before the files are gone.</summary>
    private const string DisconnectVerb = "agent-disconnect";

    private readonly Stack<IDisposable> _resources = new();
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    private Mutex? _singleInstance;
    private SettingsWindow? _settingsWindow;

    public void Dispose()
    {
        _updateTimer.Stop();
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
        if (e.Args is [DisconnectVerb])
        {
            Shutdown(DisconnectAgents());
            return;
        }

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

    /// <summary>Mostly a cache, so it does not follow the user to other computers.</summary>
    private static string SpotifyFolder() =>
        Environment.GetEnvironmentVariable(DataFolder.Variable) is { Length: > 0 } folder
            ? Path.Combine(folder, "Spotify")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dashy", "Spotify");

    /// <summary>Returns how many could not be disconnected.</summary>
    private static int DisconnectAgents() =>
        AgentConnection.All(new ErrorLog(Path.Combine(DataFolder.Path, "dashy.log"))).Count(a => a.HasEntries && a.Disconnect() is not null);

    private T Own<T>(T resource)
        where T : IDisposable
    {
        _resources.Push(resource);
        return resource;
    }

    private void Compose()
    {
        var folder = DataFolder.Path;
        var log = new ErrorLog(Path.Combine(folder, "dashy.log"));
        DispatcherUnhandledException += (_, e) => log.Write("unhandled", e.Exception);

        var store = new SettingsStore(Path.Combine(folder, "settings.json"), TimeProvider.System);
        var loaded = store.Load();
        var monitors = Own(new MonitorService());
        var coverage = Own(new WindowCoverageService(monitors));
        var shortcuts = Own(new GlobalShortcutService());
        var session = new SettingsSession(loaded.Value, store, shortcuts, StorePackage.CreateStartup(), log);
        ShowTheme(session);
        var tray = Own(new TrayIcon(() => session.IsStartupEnabled));
        var calendar = Own(new CalendarSession(
            new SecretStore(Path.Combine(folder, "calendar.dat"), "Dashy.Calendar"),
            Own(new CalendarDownloader(new HttpClientHandler { UseCookies = false })),
            GoogleClient.Load() is { } client ? Own(new GoogleApi(client, new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })) : null,
            TimeProvider.System,
            log));
        var agents = AgentConnection.All(log);
        var modules = CreateModules(folder, log, tray, calendar, session, agents);
        var signIn = Own(new SignInSession(calendar, page => Browser.Open(page, log), log));
        var notch = Own(new NotchHost(monitors, coverage, shortcuts, session, modules));
        var update = SetupInstaller.IsInstalled ? WatchUpdates(new SetupInstaller(), notch, log, Shutdown) : null;
        void ShowSettings()
        {
            if (update is { Step: not UpdateStep.None })
            {
                notch.Call();
                return;
            }

            OpenSettings(session, monitors, calendar, signIn, agents, log, modules);
        }

        signIn.Finished += (_, _) => ShowSettings();
        notch.ProblemFound += (_, problem) => tray.Warn(problem);
        tray.CenterRequested += (_, _) => notch.Center();

        tray.SettingsRequested += (_, _) => ShowSettings();
        modules.OfType<CalendarModule>().Single().ConnectRequested += (_, _) => ShowSettings();
        modules.OfType<PrompterModule>().Single().SettingsRequested += (_, _) => ShowSettings();
        modules.OfType<AgentsModule>().Single().ConnectRequested += (_, _) => ShowSettings();
        tray.ExitRequested += (_, _) => Shutdown();
        tray.StartupToggled += (_, _) => WarnIf(tray, session.SetStartup(!session.IsStartupEnabled));
        WarnIf(tray, ProblemWith(loaded.Status));
        if (!shortcuts.TryRegister(loaded.Value.Shortcut))
        {
            tray.Warn($"{ShortcutText.Format(loaded.Value.Shortcut)}: {Strings.ShortcutTaken}");
        }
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

    private void ShowTheme(SettingsSession session)
    {
        var shown = session.Current.Theme;
        CardPalette.Of(shown).ApplyTo(Resources);
        session.Changed += (_, _) =>
        {
            if (session.Current.Theme != shown)
            {
                shown = session.Current.Theme;
                CardPalette.Of(shown).ApplyTo(Resources);
            }
        };
    }

    private IReadOnlyList<INotchModule> CreateModules(
        string folder, ErrorLog log, TrayIcon tray, CalendarSession calendar, SettingsSession session, IReadOnlyList<AgentConnection> agents)
    {
        var time = TimeProvider.System;
        return
        [
            Own(new MusicModule(Own(new SteadyMediaService(new MediaService(), TimeProvider.System)), new VolumeService(), Own(new SpotifyPlayer(SpotifyFolder(), page => Browser.Open(page, log), log)), log)),
            Own(new FocusModule(
                DataFileFor<FocusState>("timer.json", Strings.TimerData, state => state.Sanitize()),
                DataFileFor<TaskData>("tasks.json", Strings.TaskData, data => data.Sanitize()),
                time)),
            Own(new CalendarModule(calendar, log)),
            Own(new ShelfModule(DataFileFor<ShelfData>("shelf.json", Strings.Shelf, data => data.Sanitize()))),
            Own(new ClipboardModule(session, new PinnedClips(new SecretStore(Path.Combine(folder, "pinned.dat"), "Dashy.Clipboard")), log, tray.Warn)),
            Own(new PrompterModule(DataFileFor<PrompterData>("prompter.json", Strings.Prompter, data => data.Sanitize()), session, CreateListening(time, log), time, log)),
            Own(new AgentsModule(AgentPipe.NameFor(folder), agents, new AgentUsage(folder, time).ReadAsync, new AgentChat(folder).AskAsync, time, log)),
        ];

        DataFile<T> DataFileFor<T>(string file, string name, Func<T, T> sanitize)
            where T : class, new() =>
            new(new JsonStore<T>(Path.Combine(folder, file), time, sanitize), name, log, tray.Warn);
    }

    private ListenSession CreateListening(TimeProvider time, ErrorLog log)
    {
        var models = Own(new SpeechModels(new HttpClientHandler { UseCookies = false }, Path.Combine(Path.GetDirectoryName(UpdateSession.DefaultFolder)!, "Speech")));
        return Own(new ListenSession(models, new ListenParts(OpenReader, OpenSound), time, log));

        ISpeechReader OpenReader(CaptionSettings settings) => new WhisperReader(
            models.PathOf(SpeechModel.Of(settings.Model)), models.PathOf(SpeechModel.Voice), settings.LanguageOr(CultureInfo.CurrentUICulture));

        ISoundSource OpenSound(CaptionSettings settings) => settings.HearsMicrophone
            ? new SoundMixer([SoundCapture.OfComputer(time), SoundCapture.OfMicrophone(time)])
            : SoundCapture.OfComputer(time);
    }

    private static string? ProblemWith(LoadStatus status) => status switch
    {
        LoadStatus.SetAside => Strings.SettingsWereInvalid,
        LoadStatus.Unreadable => Strings.SettingsUnreadable,
        _ => null,
    };

    private static void WarnIf(TrayIcon tray, string? problem)
    {
        if (problem is not null)
        {
            tray.Warn(problem);
        }
    }

    private void OpenSettings(
        SettingsSession session, MonitorService monitors, CalendarSession calendar, SignInSession signIn, IReadOnlyList<AgentConnection> agents, ErrorLog log, IReadOnlyList<INotchModule> modules)
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(
                session, monitors, calendar, signIn, agents, page => Browser.Open(page, log), [.. modules.Where(m => m.HasFailed).Select(m => m.Name)]);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }
}
