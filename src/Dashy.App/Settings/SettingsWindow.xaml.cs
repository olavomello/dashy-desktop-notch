using System.Globalization;
using System.Windows;
using System.Windows.Input;
using Dashy.App.Hosting;
using Dashy.App.Shell;
using Dashy.Core.Calendar;
using Dashy.Core.Platform;

namespace Dashy.App.Settings;

/// <summary>Changes apply as soon as they are made.</summary>
internal sealed partial class SettingsWindow : Window
{
    private readonly SettingsSession _session;
    private readonly IMonitorService _monitors;
    private readonly CalendarSession _calendar;
    private readonly Func<Uri, bool> _openPage;
    private readonly ErrorLog _log;
    private ClipboardWatcher? _clipboard;
    private CancellationTokenSource? _signIn;

    /// <param name="openPage">Opens a page in the browser. False when it could not.</param>
    public SettingsWindow(
        SettingsSession session,
        IMonitorService monitors,
        CalendarSession calendar,
        Func<Uri, bool> openPage,
        ErrorLog log,
        IReadOnlyList<string> failedModules)
    {
        (_session, _monitors, _calendar, _openPage, _log) = (session, monitors, calendar, openPage, log);
        InitializeComponent();
        FillMonitors();
        ShowCalendar();
        FailedModules.Text = $"{Strings.ModuleFailed}: {string.Join(", ", failedModules)}.";
        FailedModules.Visibility = failedModules.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ShortcutBox.Text = ShortcutText.Format(session.Current.Shortcut);
        StartupBox.IsChecked = session.IsStartupEnabled;

        MonitorBox.SelectionChanged += (_, _) => Report(_session.ChooseMonitor(((MonitorChoice)MonitorBox.SelectedItem).Id));
        SignInArea.Visibility = calendar.Google is null ? Visibility.Collapsed : Visibility.Visible;
        LinkArea.IsExpanded = calendar.Google is null;
        SignInButton.Click += OnSignInClicked;
        OpenGoogleButton.Click += OnOpenGoogleClicked;
        SaveButton.Click += (_, _) => Connect(CalendarBox.Password);
        DisconnectButton.Click += (_, _) => Report(_calendar.Disconnect());
        _calendar.Changed += OnCalendarChanged;
        StartupBox.Click += OnStartupClicked;
        ShortcutBox.PreviewKeyDown += OnShortcutKeyDown;
    }

    protected override void OnClosed(EventArgs e)
    {
        _calendar.Changed -= OnCalendarChanged;
        StopWaiting();
        _signIn?.Cancel();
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
        if (_signIn is not null)
        {
            await _signIn.CancelAsync();
            return;
        }

        using var signIn = _signIn = new CancellationTokenSource();
        Report(null);
        (SignInButton.Content, SignInText.Text) = (Strings.Cancel, Strings.SignInWaiting);
        var problem = await SignInAsync(signIn.Token);
        _signIn = null;
        (SignInButton.Content, SignInText.Text) = (Strings.SignIn, Strings.SignInHint);
        if (!signIn.IsCancellationRequested)
        {
            Report(problem);
            Activate();
        }
    }

    private async Task<string?> SignInAsync(CancellationToken cancel)
    {
        try
        {
            var token = await GoogleSignIn.RunAsync(_calendar.Google!, _openPage, cancel);
            return cancel.IsCancellationRequested ? null : token is null ? Strings.SignInRefused : _calendar.SetGoogle(token);
        }
        catch (OperationCanceledException)
        {
            return Strings.SignInTimedOut;
        }
        catch (Exception e)
        {
            _log.Write("sign in", e);
            return Strings.SignInFailed;
        }
    }

    private void OnOpenGoogleClicked(object sender, RoutedEventArgs e)
    {
        if (!_openPage(GoogleCalendarPage.For(EmailBox.Text)))
        {
            Report(Strings.CalendarNoBrowser);
            return;
        }

        Report(null);
        CalendarSteps.Text = $"{Strings.CalendarSteps}\n\n{Strings.CalendarWaiting}";
        _clipboard ??= new ClipboardWatcher(this, OnCopied);
    }

    private void OnCopied(string text)
    {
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
