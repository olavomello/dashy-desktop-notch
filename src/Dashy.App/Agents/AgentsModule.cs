using System.IO;
using System.Windows;
using System.Windows.Threading;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.App.Shell;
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
    private readonly HashSet<AgentKind> _disconnected = [];
    private readonly AgentBoard _board;
    private readonly AgentDesk _desk;
    private readonly TimeProvider _time;
    private readonly ErrorLog _log;
    private readonly AgentPipe? _pipe;
    private readonly AgentMeters _meters;
    private readonly AgentQuestion _question;
    private readonly AskDesk _asking;

    /// <param name="pipeName">Where the agents call.</param>
    /// <param name="readUsage">Asks an agent how much of the plan is used.</param>
    /// <param name="ask">Asks an agent a question of the user.</param>
    public AgentsModule(
        string pipeName,
        IReadOnlyList<AgentConnection> connections,
        Func<AgentKind, CancellationToken, Task<IReadOnlyList<AgentLimit>?>> readUsage,
        AskAgent ask,
        TimeProvider time,
        ErrorLog log)
    {
        (_connections, _time, _log) = (connections, time, log);
        _meters = new AgentMeters(readUsage, () => connections.Where(c => c.IsConnected).Select(c => c.Agent), time, log);
        _meters.Changed += (_, _) => ShowMeters();
        _question = new AgentQuestion(ask, action => _dispatcher.BeginInvoke(action), log);
        _asking = new AskDesk(_view.Ask, _question, log);
        _asking.Finished += (_, _) => Finished?.Invoke(this, EventArgs.Empty);
        _asking.Changed += (_, _) => ShowActivity();
        _board = new AgentBoard(time);
        _desk = new AgentDesk(_board, time);
        _board.Changed += (_, _) => Show();
        _desk.Called += (_, _) => Called?.Invoke(this, EventArgs.Empty);
        _view.Answered += (_, answer) => Answer(answer);
        _view.OpenRequested += (_, session) => Open(session);
        _view.ConnectRequested += (_, _) => ConnectRequested?.Invoke(this, EventArgs.Empty);
        _view.IsVisibleChanged += (_, _) => Refresh();
        foreach (var connection in connections)
        {
            connection.Changed += OnConnectionChanged;
        }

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

    public event EventHandler? Finished;

    public event EventHandler? ConnectRequested;

    public event EventHandler<MascotMood>? Reacted;

    public ModuleKind Kind => ModuleKind.Agents;

    public string Name => Strings.Agents;

    public string Glyph => "\uE99A";

    public FrameworkElement View => _view;

    public FrameworkElement ActivityView => _activityView;

    public bool IsAvailable => !HasFailed;

    public bool HasActivity => _board.Waiting > 0 || _asking.HasActivity;

    public bool HasFailed { get; }

    public MascotMood? Mood =>
        _board.Waiting > 0 ? MascotMood.Alert : _question.State == QuestionState.Answering ? MascotMood.Thinking : null;

    /// <summary>False while something fullscreen hides the notch.</summary>
    public void SetReachable(bool isReachable) => _desk.IsReachable = isReachable;

    public void Dispose()
    {
        _minute.Stop();
        foreach (var connection in _connections)
        {
            connection.Changed -= OnConnectionChanged;
        }

        _meters.Dispose();
        _question.Dispose();
        _pipe?.Dispose();
    }

    private Task<AgentAnswer> ReceiveAsync(AgentEvent happened, int process, CancellationToken gone) =>
        _dispatcher.InvokeAsync(() => _disconnected.Contains(happened.Agent) ? Task.FromResult(AgentAnswer.None) : _desk.ReceiveAsync(happened, process, gone)).Task.Unwrap();

    /// <summary>The notch shows at once what the user changed in the settings.</summary>
    private void OnConnectionChanged(object? sender, EventArgs e)
    {
        var connection = (AgentConnection)sender!;
        if (connection.IsConnected)
        {
            _disconnected.Remove(connection.Agent);
        }
        else
        {
            // A session that is already open goes on calling until it ends.
            _disconnected.Add(connection.Agent);
            _desk.Forget(connection.Agent);
        }

        Show();
        _ = _meters.RefreshAsync();
    }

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

    /// <summary>Goes to the conversation itself where the app of the agent allows it, and to its window otherwise.</summary>
    private void Open(AgentSession session)
    {
        // With no known program there is no window to look for, and the app can still find the conversation.
        var isInApp = session.ProcessId == 0 || AgentProcess.IsInside(session.ProcessId, AgentChatLink.CodexApp);
        var isOpen = (AgentChatLink.For(session, isInApp) is { } chat && Browser.OpenChat(chat, _log))
            || AgentProcess.BringForward(session.ProcessId, session.Project);
        _view.ShowProblem(isOpen ? null : Strings.AgentNoWindow);
    }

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

    private void ShowMeters() => _view.ShowMeters([.. _meters.Current.Select(p => new AgentMeter(p, _time.GetUtcNow()))]);

    private void Show()
    {
        _view.Show(_board.Calls, _board.Sessions, _time.GetUtcNow(), () => _connections.Any(c => c.IsConnected));
        ShowActivity();
    }

    private void ShowActivity()
    {
        _activityView.Show(_board.Waiting > 0 ? AgentText.Waiting(_board.Waiting) : _asking.Activity);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
