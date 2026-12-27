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
    private readonly SoundPlayer _doneSound = OpenDoneSound();
    private readonly FocusActivity _activityView = new();
    private readonly FocusTimer _timer;
    private readonly FocusView _view;
    private readonly TaskList _tasks;
    private TaskData _seenTasks;

    public FocusModule(DataFile<FocusState> timerFile, DataFile<TaskData> taskFile, TimeProvider time)
    {
        _timer = new FocusTimer(time, timerFile.Load());
        _tasks = new TaskList(taskFile.Load());
        _seenTasks = _tasks.Data;
        _view = new FocusView(_timer, _tasks);

        _timer.Changed += (_, _) => timerFile.Save(_timer.State);
        _timer.Changed += (_, _) => ShowTimer();
        _timer.Finished += (_, _) => _doneSound.Play();
        _tasks.Changed += (_, _) => taskFile.Save(_tasks.Data);
        _tasks.Changed += (_, _) => _view.ShowTasks();
        _tasks.Changed += (_, _) => ReactToTasks();
        _tick.Tick += (_, _) => Tick();
        ShowTimer();
    }

    public event EventHandler? Changed;

    public event EventHandler<MascotMood>? Reacted;

    public ModuleKind Kind => ModuleKind.Focus;

    public string Name => Strings.Focus;

    public string Glyph => "\uE916";

    public FrameworkElement View => _view;

    public FrameworkElement ActivityView => _activityView;

    public bool IsAvailable => true;

    /// <summary>A finished timer stays visible until it is dismissed, or it could go unnoticed.</summary>
    public bool HasActivity => _timer.State.Phase is FocusPhase.Running or FocusPhase.Finished;

    public bool HasFailed => false;

    public MascotMood? Mood { get; private set; }

    public void Dispose()
    {
        _tick.Stop();
        _doneSound.Dispose();
    }

    /// <summary>A soft bell of three notes, for when a timer ends.</summary>
    internal static SoundPlayer OpenDoneSound() =>
        new(Application.GetResourceStream(new Uri("pack://application:,,,/Dashy;component/Assets/Sounds/TimerDone.wav")).Stream);

    private void Tick()
    {
        _timer.Refresh();
        _view.ShowRemaining();
        ShowActivity();
        ScheduleTick();
        if (UpdateMood())
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ReactToTasks()
    {
        var reaction = MascotMoods.Of(_seenTasks, _tasks.Data);
        _seenTasks = _tasks.Data;
        if (UpdateMood())
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        if (reaction is { } mood)
        {
            Reacted?.Invoke(this, mood);
        }
    }

    private bool UpdateMood()
    {
        var before = Mood;
        Mood = MascotMoods.Of(_timer.State, _timer.Remaining, _tasks.Data.Items.Count(t => !t.IsDone));
        return Mood != before;
    }

    private void ShowTimer()
    {
        _view.ShowTimer();
        ShowActivity();
        ScheduleTick();
        UpdateMood();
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
