using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using Dashy.App;
using Dashy.App.Hosting;
using Dashy.Core.Captions;
using Dashy.Core.Platform;
using Dashy.Core.Prompter;
using Dashy.Core.Settings;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Settings;

/// <param name="Id">Null follows the main monitor.</param>
internal sealed record MonitorChoice(string? Id, string Name);

/// <summary>One theme as shown in the settings.</summary>
internal sealed record ThemeChoice(CardTheme Theme)
{
    /// <summary>The names are plain English words, so they are shown as they are.</summary>
    public string Name { get; } = Theme.ToString();

    public IBrush Surface { get; } = Palette.Brush(CardColors.Of(Theme).Surface);

    public IBrush Ink { get; } = Palette.Brush(CardColors.Of(Theme).Ink);

    public IBrush Accent { get; } = Palette.Brush(CardColors.Of(Theme).Accent);
}

/// <summary>Changes apply as soon as they are made.</summary>
internal sealed partial class SettingsWindow : Window
{
    private readonly SettingsSession _session;
    private readonly CalendarSession _calendar;
    private readonly SignInSession _signIn;

    public SettingsWindow(SettingsSession session, IReadOnlyList<MonitorInfo> monitors, CalendarSession calendar, SignInSession signIn)
    {
        (_session, _calendar, _signIn) = (session, calendar, signIn);
        InitializeComponent();
        Icon = TrayMenu.AppIcon();
        FillMonitors(monitors);
        ThemeList.ItemsSource = Enum.GetValues<CardTheme>().Select(t => new ThemeChoice(t)).ToList();
        ThemeList.SelectedIndex = (int)session.Current.Theme;
        StartupBox.IsChecked = session.IsStartupEnabled;
        SignInArea.IsVisible = calendar.Google is not null;
        ShowCalendar();
        ShowSignIn();

        MonitorBox.SelectionChanged += (_, _) => Report(_session.ChooseMonitor((MonitorBox.SelectedItem as MonitorChoice)?.Id));
        ThemeList.SelectionChanged += (_, _) => ChooseTheme();
        StartupBox.Click += (_, _) => ChangeStartup();
        SignInButton.Click += (_, _) => ToggleSignIn();
        SaveButton.Click += (_, _) => Connect();
        DisconnectButton.Click += (_, _) => Report(_calendar.Disconnect());
        FillPrompter();
        FillCaptions();
        _session.Changed += OnSettingsChanged;
        _signIn.Changed += OnSignInChanged;
        _calendar.Changed += OnCalendarChanged;
        Report(calendar.IsConnected ? null : signIn.Problem);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (Screens.ScreenFromWindow(this) is { } screen)
        {
            MaxHeight = screen.WorkingArea.Height / screen.Scaling; // It scrolls on small screens.
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _session.Changed -= OnSettingsChanged;
        _signIn.Changed -= OnSignInChanged;
        _calendar.Changed -= OnCalendarChanged;
        base.OnClosed(e);
    }

    private void FillPrompter()
    {
        var now = _session.Current.Prompter;
        PaceRow.Set(Strings.PrompterSpeed, Strings.PrompterPace, PrompterSettings.SlowestPace, PrompterSettings.FastestPace, PrompterSettings.PaceStep, now.Pace, v => Change(p => p with { Pace = v }));
        TextSizeRow.Set(Strings.PrompterTextSize, "{0}", PrompterSettings.SmallestText, PrompterSettings.LargestText, 2, now.TextSize, v => Change(p => p with { TextSize = v }));
        LinesRow.Set(Strings.PrompterLines, "{0}", PrompterSettings.FewestLines, PrompterSettings.MostLines, 1, now.Lines, v => Change(p => p with { Lines = v }));
        CountdownRow.Set(Strings.PrompterWait, Strings.PrompterSeconds, 0, PrompterSettings.LongestCountdown, 1, now.Countdown, v => Change(p => p with { Countdown = v }));
        Tie(MarkBox, now.MarksWord, (p, v) => p with { MarksWord = v });
        Tie(CenterBox, now.IsCentered, (p, v) => p with { IsCentered = v });
        Tie(MirrorBox, now.IsMirrored, (p, v) => p with { IsMirrored = v });
        Tie(PrivateBox, now.IsPrivate, (p, v) => p with { IsPrivate = v });
        PrivateBox.IsVisible = OperatingSystem.IsMacOS(); // Linux has nothing like it.

        void Change(Func<PrompterSettings, PrompterSettings> change) => Report(_session.ChangePrompter(change));

        void Tie(CheckBox box, bool value, Func<PrompterSettings, bool, PrompterSettings> change)
        {
            box.IsChecked = value;
            box.Click += (_, _) => Change(p => change(p, box.IsChecked == true));
        }
    }

    private void FillCaptions()
    {
        var now = _session.Current.Captions;
        LanguageBox.ItemsSource = SpeechLanguage.All.Select(l => l.Name).Prepend(Texts.CaptionSameLanguage).ToList();
        LanguageBox.SelectedIndex = SpeechLanguage.All.Select(l => l.Code).Prepend(null).ToList().IndexOf(now.Language);
        ModelBox.ItemsSource = new[] { Strings.CaptionFast, Strings.CaptionAccurate };
        ModelBox.SelectedIndex = (int)now.Model;
        MicrophoneBox.IsChecked = now.HearsMicrophone;

        LanguageBox.SelectionChanged += (_, _) => Change(c => c with { Language = LanguageBox.SelectedIndex > 0 ? SpeechLanguage.All[LanguageBox.SelectedIndex - 1].Code : null });
        ModelBox.SelectionChanged += (_, _) => Change(c => c with { Model = (SpeechModelKind)ModelBox.SelectedIndex });
        MicrophoneBox.Click += (_, _) => Change(c => c with { HearsMicrophone = MicrophoneBox.IsChecked == true });

        void Change(Func<CaptionSettings, CaptionSettings> change) => Report(_session.ChangeCaptions(change));
    }

    /// <summary>The speed also changes in the notch, while reading.</summary>
    private void OnSettingsChanged(object? sender, EventArgs e) => PaceRow.Show(_session.Current.Prompter.Pace);

    private void FillMonitors(IReadOnlyList<MonitorInfo> monitors)
    {
        var choices = new List<MonitorChoice> { new(null, Strings.PrimaryMonitor) };
        choices.AddRange(monitors.Select(m => new MonitorChoice(m.Id, $"{m.Name} ({m.Bounds.Width} × {m.Bounds.Height})")));
        var chosen = _session.Current.MonitorId;
        if (choices.All(c => c.Id != chosen))
        {
            choices.Add(new(chosen, Strings.UnavailableMonitor));
        }

        MonitorBox.ItemsSource = choices;
        MonitorBox.SelectedItem = choices.First(c => c.Id == chosen);
    }

    private void ChooseTheme()
    {
        if (ThemeList.SelectedItem is ThemeChoice choice)
        {
            Report(_session.ChooseTheme(choice.Theme));
        }
    }

    private void ChangeStartup()
    {
        Report(_session.SetStartup(StartupBox.IsChecked == true));
        StartupBox.IsChecked = _session.IsStartupEnabled;
    }

    private async void ToggleSignIn()
    {
        if (_signIn.IsRunning)
        {
            _signIn.Cancel();
            return;
        }

        await _signIn.StartAsync();
    }

    private void Connect()
    {
        var problem = _calendar.SetLink(CalendarBox.Text ?? "");
        Report(problem);
        if (problem is null)
        {
            CalendarBox.Clear();
        }
    }

    private void OnSignInChanged(object? sender, EventArgs e)
    {
        ShowSignIn();
        Report(_signIn.Problem);
    }

    private void OnCalendarChanged(object? sender, EventArgs e) => ShowCalendar();

    private void ShowSignIn() => (SignInButton.Content, SignInText.Text) =
        _signIn.IsRunning ? (Strings.Cancel, Strings.SignInWaiting) : (Strings.SignIn, Strings.SignInHint);

    private void ShowCalendar()
    {
        var status = _calendar.Status;
        var isWorking = _calendar.IsConnected && !status.NeedsSignIn;
        (ConnectArea.IsVisible, ConnectedArea.IsVisible) = (!isWorking, isWorking);
        CalendarStatusText.Text = status.UpdatedAt is not null
            ? string.Format(CultureInfo.InvariantCulture, Strings.CalendarConnected, status.Events.Count)
            : status.HasFailed ? Strings.CalendarUnreachable : Strings.CalendarChecking;
    }

    private void Report(string? problem) => (Message.Text, Message.IsVisible) = (problem, problem is not null);
}
