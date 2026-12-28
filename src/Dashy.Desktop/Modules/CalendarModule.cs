using Avalonia.Controls;
using Avalonia.Threading;
using Dashy.App;
using Dashy.App.Hosting;
using Dashy.App.Modules;
using Dashy.Core.Calendar;
using Dashy.Core.Notch;
using Dashy.Desktop.Panel;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Modules;

internal sealed class CalendarModule : INotchModule
{
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly CalendarView _view = new();
    private readonly CalendarSession _session;

    /// <param name="openPage">Opens a page in the browser. False when it could not.</param>
    public CalendarModule(CalendarSession session, Func<Uri, bool> openPage)
    {
        _session = session;
        _view.ConnectRequested += (_, _) => ConnectRequested?.Invoke(this, EventArgs.Empty);
        // Core only offers known meeting services.
        _view.JoinRequested += (_, link) => Reacted?.Invoke(this, openPage(link) ? MascotMood.Action : MascotMood.Confused);
        _session.Changed += OnSessionChanged;
        _tick.Tick += (_, _) => Update();
        _tick.Start();
        Update();
    }

    public event EventHandler? Changed;

    public event EventHandler<MascotMood>? Reacted;

    /// <summary>The user wants to set up the calendar.</summary>
    public event EventHandler? ConnectRequested;

    public ModuleKind Kind => ModuleKind.Calendar;

    public string Name => Strings.Calendar;

    public IconKind Icon => IconKind.Calendar;

    public Control View => _view;

    public ActivityView Activity { get; } = new(IconKind.Calendar, hidesClock: true);

    public bool HasActivity { get; private set; }

    public MascotMood? Mood { get; private set; }

    public void Dispose()
    {
        _tick.Stop();
        _session.Changed -= OnSessionChanged;
    }

    private MascotMood? CurrentMood(bool isEventClose) =>
        isEventClose ? MascotMood.Alert
        : _session.Status.HasFailed ? MascotMood.Confused
        : _session.IsConnected && _session.Status.UpdatedAt is null ? MascotMood.Thinking
        : null;

    private void OnSessionChanged(object? sender, EventArgs e) => Update();

    private async void Update()
    {
        Show(DateTimeOffset.UtcNow);
        await _session.UpdateIfDueAsync();
    }

    private void Show(DateTimeOffset now)
    {
        _view.Show(_session.Status, _session.IsConnected, now);
        var close = Agenda.Close(_session.Status.Events, now);
        if (close is not null)
        {
            Activity.Show(close.Title.Length > 0 ? close.Title : Strings.EventUntitled, EventText.Countdown(close, now));
        }

        var mood = CurrentMood(close is not null);
        if (HasActivity != close is not null || Mood != mood)
        {
            (HasActivity, Mood) = (close is not null, mood);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
