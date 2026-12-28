using System.IO;
using System.Windows;
using System.Windows.Threading;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.Core.Agents;
using Dashy.Core.Notch;
using Dashy.Windows.Agents;

namespace Dashy.App.Agents;

/// <summary>What the coding agents are doing, and the requests that wait for the user.</summary>
internal sealed class AgentsModule : INotchModule
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _minute = new() { Interval = TimeSpan.FromMinutes(1) };
    private readonly AgentsActivity _activityView = new();
    private readonly AgentsView _view = new();
    private readonly IReadOnlyList<AgentConnection> _connections;
    private readonly AgentBoard _board;
    private readonly AgentDesk _desk;
    private readonly TimeProvider _time;
    private readonly AgentPipe? _pipe;
    private readonly AgentMeters _meters;

    /// <param name="pipeName">Where the agents call.</param>
    /// <param name="readUsage">Asks an agent how much of the plan is used.</param>
    public AgentsModule(
        string pipeName,
        IReadOnlyList<AgentConnection> connections,
        Func<AgentKind, CancellationToken, Task<IReadOnlyList<AgentLimit>?>> readUsage,
        TimeProvider time,
        ErrorLog log)
    {
        (_connections, _time) = (connections, time);
        _meters = new AgentMeters(readUsage, () => connections.Where(c => c.IsConnected).Select(c => c.Agent), time, log);
        _meters.Changed += (_, _) => ShowMeters();
        _board = new AgentBoard(time);
        _desk = new AgentDesk(_board, time);
        _board.Changed += (_, _) => Show();
        _desk.Called += (_, _) => Called?.Invoke(this, EventArgs.Empty);
        _view.Answered += (_, answer) => Answer(answer);
        _view.OpenRequested += (_, session) => Open(session);
        _view.ConnectRequested += (_, _) => ConnectRequested?.Invoke(this, EventArgs.Empty);
        _view.IsVisibleChanged += (_, _) => Refresh();
        _minute.Tick += (_, _) => Refresh();
        _minute.Start();
        try
        {
            _pipe = new AgentPipe(pipeName, ReceiveAsync, e => log.Write("agent call", e));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            HasFailed = true;
            log.Write("open agent pipe", e);
        }

        Show();
    }

    public event EventHandler? Changed;

    public event EventHandler? Called;

    public event EventHandler? ConnectRequested;

    public event EventHandler<MascotMood>? Reacted;

    public ModuleKind Kind => ModuleKind.Agents;

    public string Name => Strings.Agents;

    public string Glyph => "\uE99A";

    public FrameworkElement View => _view;

    public FrameworkElement ActivityView => _activityView;

    public bool IsAvailable => !HasFailed;

    public bool HasActivity => _board.Waiting > 0;

    public bool HasFailed { get; }

    public MascotMood? Mood => HasActivity ? MascotMood.Alert : null;

    /// <summary>False while something fullscreen hides the notch.</summary>
    public void SetReachable(bool isReachable) => _desk.IsReachable = isReachable;

    public void Dispose()
    {
        _minute.Stop();
        _meters.Dispose();
        _pipe?.Dispose();
    }

    private Task<AgentAnswer> ReceiveAsync(AgentEvent happened, int process, CancellationToken gone) =>
        _dispatcher.InvokeAsync(() => _desk.ReceiveAsync(happened, process, gone)).Task.Unwrap();

    private void Answer(AgentAnswer answer)
    {
        if (_board.Calls is not [var call, ..])
        {
            return;
        }

        _desk.Answer(call, answer);
        if (answer == AgentAnswer.None)
        {
            Open(call.Session);
        }
        else
        {
            Reacted?.Invoke(this, answer == AgentAnswer.Allow ? MascotMood.Action : MascotMood.Ready);
        }
    }

    private void Open(AgentSession session) =>
        _view.ShowProblem(AgentProcess.BringForward(session.ProcessId, session.Project) ? null : Strings.AgentNoWindow);

    private void Refresh()
    {
        if (_board.Sessions.Count > 0)
        {
            var running = AgentProcess.Running();
            _board.Sweep(running.Contains);
        }

        Show();
        if (_view.IsVisible)
        {
            ShowMeters();
            _ = _meters.RefreshAsync();
        }
    }

    private void ShowMeters() => _view.ShowMeters([.. _meters.Current.Select(m => new AgentMeter(m.Agent, m.Limits, _time.GetUtcNow()))]);

    private void Show()
    {
        _view.Show(_board.Calls, _board.Sessions, _time.GetUtcNow(), () => _connections.Any(c => c.IsConnected));
        _activityView.Show(AgentText.Waiting(_board.Waiting));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
