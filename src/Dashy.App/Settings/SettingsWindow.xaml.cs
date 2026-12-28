using System.Globalization;
using System.Windows;
using System.Windows.Input;
using Dashy.App.Agents;
using Dashy.App.Hosting;
using Dashy.App.Shell;
using Dashy.Core.Agents;
using Dashy.Core.Calendar;
using Dashy.Core.Platform;
using Dashy.Core.Settings;
using Dashy.Windows;

namespace Dashy.App.Settings;

/// <summary>Changes apply as soon as they are made.</summary>
internal sealed partial class SettingsWindow : Window
{
    private readonly SettingsSession _session;
    private readonly IMonitorService _monitors;
    private readonly CalendarSession _calendar;
    private readonly SignInSession _signIn;
    private readonly IReadOnlyList<AgentConnection> _agents;
    private readonly Func<Uri, bool> _openPage;
    private ClipboardWatcher? _clipboard;

    /// <param name="openPage">Opens a page in the browser. False when it could not.</param>
    public SettingsWindow(
        SettingsSession session,
        IMonitorService monitors,
        CalendarSession calendar,
        SignInSession signIn,
        IReadOnlyList<AgentConnection> agents,
        Func<Uri, bool> openPage,
        IReadOnlyList<string> failedModules)
    {
        (_session, _monitors, _calendar, _signIn, _agents, _openPage) = (session, monitors, calendar, signIn, agents, openPage);
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height; // It scrolls on small screens.
        FillMonitors();
        ShowCalendar();
        ShowSignIn();
        ShowAgents();
        AgentHint.Text = AboutAgents;
        FailedModules.Text = $"{Strings.ModuleFailed}: {string.Join(", ", failedModules)}.";
        FailedModules.Visibility = failedModules.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ShortcutBox.Text = ShortcutText.Format(session.Current.Shortcut);
        StartupBox.IsChecked = session.IsStartupEnabled;

        ThemeList.ItemsSource = Enum.GetValues<CardTheme>().Select(t => new ThemeChoice(t)).ToList();
        ThemeList.SelectedIndex = (int)session.Current.Theme;

        ThemeList.SelectionChanged += (_, _) => Report(_session.ChooseTheme(((ThemeChoice)ThemeList.SelectedItem).Theme));
        MonitorBox.SelectionChanged += (_, _) => Report(_session.ChooseMonitor(((MonitorChoice)MonitorBox.SelectedItem).Id));
        SignInArea.Visibility = calendar.Google is null ? Visibility.Collapsed : Visibility.Visible;
        LinkArea.IsExpanded = calendar.Google is null;
        SignInButton.Click += OnSignInClicked;
        _signIn.Changed += OnSignInChanged;
        OpenGoogleButton.Click += OnOpenGoogleClicked;
        AuthorLink.Click += (_, _) => Report(_openPage(AuthorLink.NavigateUri) ? null : Strings.CalendarNoBrowser);
        SaveButton.Click += (_, _) => Connect(CalendarBox.Password);
        DisconnectButton.Click += (_, _) => Report(_calendar.Disconnect());
        _calendar.Changed += OnCalendarChanged;
        StartupBox.Click += OnStartupClicked;
        ShortcutBox.PreviewKeyDown += OnShortcutKeyDown;
        Report(calendar.IsConnected ? null : _signIn.Problem);
    }

    /// <summary>The Store removes an app without letting it clean up first.</summary>
    private static string AboutAgents => StorePackage.IsPresent ? $"{Strings.AgentsPrivacy} {Strings.AgentsBeforeRemoving}" : Strings.AgentsPrivacy;

    protected override void OnClosed(EventArgs e)
    {
        _calendar.Changed -= OnCalendarChanged;
        StopWaiting();
        _signIn.Changed -= OnSignInChanged;
        base.OnClosed(e);
    }

    private void FillMonitors()
    {
        var choices = new List<MonitorChoice> { new(null, Strings.PrimaryMonitor) };
        choices.AddRange(_monitors.Monitors.Select(m => new MonitorChoice(m.Id, $"{m.Name} ({m.Bounds.Width} × {m.Bounds.Height})")));
        var chosen = _session.Current.MonitorId;
        if (choices.All(c => c.Id != chosen))
        {
            choices.Add(new(chosen, Strings.UnavailableMonitor));
        }

        MonitorBox.ItemsSource = choices;
        MonitorBox.SelectedItem = choices.First(c => c.Id == chosen);
    }

    private void ShowCalendar()
    {
        var status = _calendar.Status;
        var isWorking = _calendar.IsConnected && !status.NeedsSignIn;
        ConnectArea.Visibility = isWorking ? Visibility.Collapsed : Visibility.Visible;
        ConnectedArea.Visibility = isWorking ? Visibility.Visible : Visibility.Collapsed;
        CalendarStatusText.Text = status.UpdatedAt is not null
            ? string.Format(CultureInfo.InvariantCulture, Strings.CalendarConnected, status.Events.Count)
            : status.HasFailed ? Strings.CalendarUnreachable : Strings.CalendarChecking;
    }

    private void OnCalendarChanged(object? sender, EventArgs e) => ShowCalendar();

    private async void OnSignInClicked(object sender, RoutedEventArgs e)
    {
        if (_signIn.IsRunning)
        {
            _signIn.Cancel();
            return;
        }

        await _signIn.StartAsync();
    }

    private void OnSignInChanged(object? sender, EventArgs e)
    {
        ShowSignIn();
        Report(_signIn.Problem);
    }

    private void ShowSignIn() => (SignInButton.Content, SignInText.Text) =
        _signIn.IsRunning ? (Strings.Cancel, Strings.SignInWaiting) : (Strings.SignIn, Strings.SignInHint);

    private void OnOpenGoogleClicked(object sender, RoutedEventArgs e)
    {
        if (!_openPage(GoogleCalendarPage.For(EmailBox.Text)))
        {
            Report(Strings.CalendarNoBrowser);
            return;
        }

        Report(null);
        CalendarSteps.Text = $"{Strings.CalendarSteps}\n\n{Strings.CalendarWaiting}";
        _clipboard ??= new ClipboardWatcher(OnCopied);
    }

    private void OnCopied()
    {
        var text = Clipboard.ContainsText() ? Clipboard.GetText() : "";
        switch (GoogleCalendarPage.Identify(text))
        {
            case GoogleAddress.Secret:
                Connect(text);
                Activate();
                break;
            case GoogleAddress.Public:
                Report(Strings.CalendarIsPublic);
                Activate();
                break;
        }
    }

    private void Connect(string link)
    {
        var problem = _calendar.SetLink(link);
        Report(problem);
        if (problem is null)
        {
            CalendarBox.Clear();
            StopWaiting();
        }
    }

    private void StopWaiting()
    {
        _clipboard?.Dispose();
        _clipboard = null;
        CalendarSteps.Text = Strings.CalendarSteps;
    }

    private void ShowAgents() => AgentList.ItemsSource = _agents.Select(a => new AgentChoice(a)).ToList();

    private void OnAgentClicked(object sender, RoutedEventArgs e)
    {
        var agent = ((AgentChoice)((FrameworkElement)sender).DataContext).Connection;
        var isConnecting = !agent.HasEntries;
        var problem = isConnecting ? agent.Connect() : agent.Disconnect();
        Report(problem);
        AgentHint.Text = problem is not null || !isConnecting ? AboutAgents
            : agent.Agent switch
            {
                AgentKind.Codex => Strings.AgentCodexTrust,
                AgentKind.Copilot => Strings.AgentCopilotNext,
                AgentKind.Gemini => Strings.AgentGeminiNext,
                _ => Strings.AgentClaudeNext,
            };
        ShowAgents();
    }

    private void OnStartupClicked(object sender, RoutedEventArgs e)
    {
        Report(_session.SetStartup(StartupBox.IsChecked == true));
        StartupBox.IsChecked = _session.IsStartupEnabled;
    }

    private void OnShortcutKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.Tab or Key.Escape && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {
            return;
        }

        e.Handled = true;
        if (ShortcutText.FromKeys(key, Keyboard.Modifiers) is not { } shortcut)
        {
            return;
        }

        Report(_session.ChangeShortcut(shortcut));
        ShortcutBox.Text = ShortcutText.Format(_session.Current.Shortcut);
    }

    private void Report(string? problem)
    {
        Message.Text = problem;
        Message.Visibility = problem is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private sealed record MonitorChoice(string? Id, string Name);
}
