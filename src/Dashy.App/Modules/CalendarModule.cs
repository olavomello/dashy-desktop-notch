using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.Core.Calendar;
using Dashy.Core.Notch;

namespace Dashy.App.Modules;

internal sealed class CalendarModule : INotchModule
{
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly CalendarView _view = new();
    private readonly CalendarActivity _activityView = new();
    private readonly CalendarSession _session;
    private readonly ErrorLog _log;

    public CalendarModule(CalendarSession session, ErrorLog log)
    {
        (_session, _log) = (session, log);
        _view.ConnectRequested += (_, _) => ConnectRequested?.Invoke(this, EventArgs.Empty);
        _view.JoinRequested += (_, link) => Open(link);
        _view.IsVisibleChanged += (_, _) => Update();
        _session.Changed += OnSessionChanged;
        _tick.Tick += (_, _) => Update();
        _tick.Start();
        Update();
    }

    public event EventHandler? Changed;

    /// <summary>The user wants to set up the calendar.</summary>
    public event EventHandler? ConnectRequested;

    public ModuleKind Kind => ModuleKind.Calendar;

    public string Name => Strings.Calendar;

    public string Glyph => "\uE787";

    public FrameworkElement View => _view;

    public FrameworkElement ActivityView => _activityView;

    public bool ActivityHidesClock => true;

    public bool IsAvailable => true;

    public bool HasActivity { get; private set; }

    public bool HasFailed => false;

    public void Dispose()
    {
        _tick.Stop();
        _session.Changed -= OnSessionChanged;
    }

    private void OnSessionChanged(object? sender, EventArgs e) => Update();

    private async void Update()
    {
        Show(DateTimeOffset.UtcNow);
        await _session.UpdateIfDueAsync();
    }

    private void Show(DateTimeOffset now)
    {
        _view.Show(_session.Status, _session.HasLink, now);
        var close = Agenda.Close(_session.Status.Events, now);
        if (close is not null)
        {
            _activityView.Show(close.Title.Length > 0 ? close.Title : Strings.EventUntitled, EventText.Countdown(close, now));
        }

        if (HasActivity != close is not null)
        {
            HasActivity = !HasActivity;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Open(Uri link)
    {
        try
        {
            // Core only offers https links of known meeting services.
            Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            _log.Write("open meeting", e);
        }
    }
}
