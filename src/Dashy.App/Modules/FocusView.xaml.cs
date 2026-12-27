using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Dashy.Core.Focus;

namespace Dashy.App.Modules;

internal sealed partial class FocusView : UserControl
{
    private const string PauseGlyph = "\uE769";
    private const string PlayGlyph = "\uE768";
    private const int MinuteStep = 5;
    private const int MostMinutes = 180;

    private readonly FocusTimer _timer;
    private readonly TaskList _tasks;
    private int _customMinutes = 10;

    public FocusView(FocusTimer timer, TaskList tasks)
    {
        (_timer, _tasks) = (timer, tasks);
        InitializeComponent();
        StartFocusButton.Click += (_, _) => _timer.Start(FocusKind.Focus);
        StartBreakButton.Click += (_, _) => _timer.Start(FocusKind.ShortBreak);
        StartCustomButton.Click += (_, _) => _timer.StartCustom(TimeSpan.FromMinutes(_customMinutes));
        LessButton.Click += (_, _) => ChangeMinutes(-MinuteStep);
        MoreButton.Click += (_, _) => ChangeMinutes(MinuteStep);
        PauseButton.Click += (_, _) => TogglePause();
        StopButton.Click += (_, _) => _timer.Clear();
        DismissButton.Click += (_, _) => _timer.Clear();
        NextButton.Click += (_, _) => _timer.Start(_timer.Next);
        NewTaskBox.MaxLength = TaskList.MaxTextLength;
        NewTaskBox.TextChanged += (_, _) => Hint.Visibility = NewTaskBox.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
        NewTaskBox.KeyDown += OnNewTaskKeyDown;
        ChangeMinutes(0);
        ShowTimer();
        ShowTasks();
    }

    public void ShowRemaining() => RemainingText.Text = FocusText.Remaining(_timer.Remaining);

    public void ShowTimer()
    {
        var phase = _timer.State.Phase;
        IdlePanel.Visibility = VisibleIf(phase == FocusPhase.Idle);
        TimerPanel.Visibility = VisibleIf(phase != FocusPhase.Idle);
        RunningButtons.Visibility = VisibleIf(phase is FocusPhase.Running or FocusPhase.Paused);
        FinishedButtons.Visibility = VisibleIf(phase == FocusPhase.Finished);

        var name = FocusText.NameOf(_timer.State.Kind);
        KindText.Text = phase == FocusPhase.Finished ? $"{name}: {Strings.TimerFinished}" : name;
        PauseButton.Content = phase == FocusPhase.Paused ? PlayGlyph : PauseGlyph;
        AutomationProperties.SetName(PauseButton, phase == FocusPhase.Paused ? Strings.ResumeTimer : Strings.PauseTimer);
        NextButton.Content = $"{FocusText.NameOf(_timer.Next)} {FocusTimer.DurationOf(_timer.Next).TotalMinutes:0} min";
        ShowRemaining();
    }

    public void ShowTasks() => Tasks.ItemsSource = _tasks.Data.Items;

    private static Visibility VisibleIf(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;

    private void ChangeMinutes(int change)
    {
        _customMinutes = Math.Clamp(_customMinutes + change, MinuteStep, MostMinutes);
        StartCustomButton.Content = $"{_customMinutes} min";
        AutomationProperties.SetName(StartCustomButton, $"{Strings.CustomTimer} {_customMinutes} min");
    }

    private void TogglePause()
    {
        if (_timer.State.Phase == FocusPhase.Paused)
        {
            _timer.Resume();
        }
        else
        {
            _timer.Pause();
        }
    }

    private void OnNewTaskKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _tasks.Add(NewTaskBox.Text))
        {
            NewTaskBox.Clear();
        }
    }

    private void OnTaskToggled(object sender, RoutedEventArgs e) => _tasks.Toggle(ItemOf(sender).Id);

    private void OnTaskRemoved(object sender, RoutedEventArgs e) => _tasks.Remove(ItemOf(sender).Id);

    private static TaskItem ItemOf(object sender) => (TaskItem)((FrameworkElement)sender).DataContext;
}
