using System.Media;
using System.Windows;
using System.Windows.Threading;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.Core.Focus;
using Dashy.Core.Notch;

namespace Dashy.App.Modules;

internal sealed class FocusModule : INotchModule
{
    private static readonly TimeSpan TickMargin = TimeSpan.FromMilliseconds(15);

    private readonly DispatcherTimer _tick = new();
    private readonly FocusActivity _activityView = new();
    private readonly FocusTimer _timer;
    private readonly FocusView _view;

    public FocusModule(DataFile<FocusState> timerFile, DataFile<TaskData> taskFile, TimeProvider time)
    {
        _timer = new FocusTimer(time, timerFile.Load());
        var tasks = new TaskList(taskFile.Load());
        _view = new FocusView(_timer, tasks);

        _timer.Changed += (_, _) => timerFile.Save(_timer.State);
        _timer.Changed += (_, _) => ShowTimer();
        _timer.Finished += (_, _) => SystemSounds.Asterisk.Play();
        tasks.Changed += (_, _) => taskFile.Save(tasks.Data);
        tasks.Changed += (_, _) => _view.ShowTasks();
        _tick.Tick += (_, _) => Tick();
        ShowTimer();
    }

    public event EventHandler? Changed;

    public ModuleKind Kind => ModuleKind.Focus;

    public string Name => Strings.Focus;

    public string Glyph => "\uE916";

    public FrameworkElement View => _view;

    public FrameworkElement ActivityView => _activityView;

    public bool IsAvailable => true;

    /// <summary>A finished timer stays visible until it is dismissed, or it could go unnoticed.</summary>
    public bool HasActivity => _timer.State.Phase is FocusPhase.Running or FocusPhase.Finished;

    public bool HasFailed => false;

    public void Dispose() => _tick.Stop();

    private void Tick()
    {
        _timer.Refresh();
        _view.ShowRemaining();
        ShowActivity();
        ScheduleTick();
    }

    private void ShowTimer()
    {
        _view.ShowTimer();
        ShowActivity();
        ScheduleTick();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ShowActivity() => _activityView.Show(
        _timer.State.Phase == FocusPhase.Finished ? Strings.TimerFinished : FocusText.Remaining(_timer.Remaining));

    /// <summary>Ticks just after each whole second, and only while running.</summary>
    private void ScheduleTick()
    {
        _tick.Interval = TimeSpan.FromTicks(_timer.Remaining.Ticks % TimeSpan.TicksPerSecond) + TickMargin;
        _tick.IsEnabled = _timer.State.Phase == FocusPhase.Running;
    }
}
