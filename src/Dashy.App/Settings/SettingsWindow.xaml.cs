using System.Windows;
using System.Windows.Input;
using Dashy.App.Hosting;
using Dashy.Core.Platform;

namespace Dashy.App.Settings;

/// <summary>Changes apply as soon as they are made.</summary>
internal sealed partial class SettingsWindow : Window
{
    private readonly SettingsSession _session;
    private readonly IMonitorService _monitors;
    private readonly CalendarSession _calendar;

    public SettingsWindow(SettingsSession session, IMonitorService monitors, CalendarSession calendar, IReadOnlyList<string> failedModules)
    {
        (_session, _monitors, _calendar) = (session, monitors, calendar);
        InitializeComponent();
        FillMonitors();
        ShowCalendar();
        FailedModules.Text = $"{Strings.ModuleFailed}: {string.Join(", ", failedModules)}.";
        FailedModules.Visibility = failedModules.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ShortcutBox.Text = ShortcutText.Format(session.Current.Shortcut);
        StartupBox.IsChecked = session.IsStartupEnabled;

        MonitorBox.SelectionChanged += (_, _) => Report(_session.ChooseMonitor(((MonitorChoice)MonitorBox.SelectedItem).Id));
        CalendarButton.Click += OnCalendarClicked;
        StartupBox.Click += OnStartupClicked;
        ShortcutBox.PreviewKeyDown += OnShortcutKeyDown;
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
        CalendarBox.Clear();
        CalendarBox.Visibility = CalendarHint.Visibility = _calendar.HasLink ? Visibility.Collapsed : Visibility.Visible;
        CalendarSaved.Visibility = _calendar.HasLink ? Visibility.Visible : Visibility.Collapsed;
        CalendarButton.Content = _calendar.HasLink ? Strings.Disconnect : Strings.Save;
    }

    private void OnCalendarClicked(object sender, RoutedEventArgs e)
    {
        var problem = _calendar.HasLink ? _calendar.RemoveLink() : _calendar.SetLink(CalendarBox.Password);
        Report(problem);
        if (problem is null)
        {
            ShowCalendar();
        }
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
