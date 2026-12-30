namespace Dashy.Core.Agents;

public enum AgentStatus
{
    Idle,
    Working,

    /// <summary>Waiting for the user to allow something.</summary>
    Asking,

    /// <summary>It asked, and the answer was left to its own screen.</summary>
    Asked,

    /// <summary>It finished a turn, and the next one is up to the user.</summary>
    YourTurn,
}

/// <param name="ProcessId">The agent, or zero when unknown.</param>
public sealed record AgentSession(AgentKind Agent, string Id, string Folder, AgentStatus Status, DateTimeOffset Since, int ProcessId)
{
    /// <summary>The conversation in the app of the agent, when it runs there.</summary>
    public string? Chat { get; init; }

    /// <summary>Last part of the folder, which is what people call the project.</summary>
    public string Project => AgentRequest.Reveal(Folder.TrimEnd('\\', '/').Split('\\', '/')[^1]);
}

/// <summary>A request waiting for the user.</summary>
public sealed record AgentCall(AgentSession Session, AgentRequest Request, DateTimeOffset At)
{
    public Guid Id { get; } = Guid.NewGuid();
}

/// <summary>What every agent is doing. Call it from one thread.</summary>
public sealed class AgentBoard(TimeProvider time)
{
    public const int MaxSessions = 50;
    public static readonly TimeSpan Forgotten = TimeSpan.FromHours(24);

    /// <summary>How long a question on another screen is worth a notice here.</summary>
    public static readonly TimeSpan Noticed = TimeSpan.FromMinutes(1);

    private readonly List<AgentSession> _sessions = [];
    private readonly List<AgentCall> _calls = [];
    private readonly HashSet<(AgentKind Agent, string Id)> _askingThere = [];

    public event EventHandler? Changed;

    /// <summary>Those that need the user first, and then the most recent.</summary>
    public IReadOnlyList<AgentSession> Sessions =>
        [.. _sessions.OrderBy(s => s.Status switch { AgentStatus.Asking => 0, AgentStatus.Asked or AgentStatus.YourTurn => 1, AgentStatus.Working => 2, _ => 3 })
            .ThenByDescending(s => s.Since)];

    /// <summary>Oldest first.</summary>
    public IReadOnlyList<AgentCall> Calls => _calls;

    /// <summary>Requests that wait here, and those that an agent has just made on its own screen.</summary>
    public int Waiting => _calls.Count + _sessions.Count(s => _askingThere.Contains((s.Agent, s.Id)) && time.GetUtcNow() - s.Since < Noticed);

    /// <summary>Takes in an event. Returns the request it brought, if any.</summary>
    public AgentCall? Receive(AgentEvent happened, int processId)
    {
        var old = _sessions.Find(s => s.Agent == happened.Agent && s.Id == happened.SessionId);
        _sessions.RemoveAll(s => s == old);
        AgentCall? call = null;
        if (happened.Kind == AgentEventKind.AskingThere)
        {
            _askingThere.Add((happened.Agent, happened.SessionId));
        }
        else if (happened.Kind != AgentEventKind.Started)
        {
            _askingThere.Remove((happened.Agent, happened.SessionId));
        }

        if (happened.Kind == AgentEventKind.Ended)
        {
            Drop(happened);
        }
        else
        {
            // News travel side by side, so the start of a session may arrive after what happened first in it.
            var status = happened.Kind == AgentEventKind.Started && old is not null ? old.Status : StatusOf(happened.Kind);
            // Gemini tells of every step of its work, which is all one piece.
            var since = status == AgentStatus.Working && old?.Status == status ? old.Since : time.GetUtcNow();
            var session = new AgentSession(
                happened.Agent, happened.SessionId, happened.Folder, status, since, processId == 0 && old is not null ? old.ProcessId : processId)
            {
                Chat = happened.Chat ?? old?.Chat,
            };
            _sessions.Add(session);
            if (_sessions.Count > MaxSessions)
            {
                _sessions.Remove(_sessions.MinBy(s => s.Since)!);
            }

            if (happened.Request is { } request)
            {
                call = new(session, request, session.Since);
                _calls.Add(call);
            }
            else if (happened.Kind != AgentEventKind.Started)
            {
                // It moved on, so what it had asked was answered elsewhere.
                Drop(happened);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return call;
    }

    /// <summary>The request no longer waits here.</summary>
    /// <param name="status">What its session does now.</param>
    public void Settle(AgentCall call, AgentStatus status)
    {
        if (_calls.RemoveAll(c => c.Id == call.Id) == 0)
        {
            return;
        }

        var index = _sessions.FindIndex(s => s.Agent == call.Session.Agent && s.Id == call.Session.Id);
        if (index >= 0 && _calls.TrueForAll(c => c.Session.Agent != call.Session.Agent || c.Session.Id != call.Session.Id))
        {
            _sessions[index] = _sessions[index] with { Status = status, Since = time.GetUtcNow() };
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Forgets sessions that closed without telling.</summary>
    public void Sweep(Func<int, bool> isRunning)
    {
        var limit = time.GetUtcNow() - Forgotten;
        var gone = _sessions.RemoveAll(s =>
            _calls.TrueForAll(c => c.Session.Id != s.Id) && (s.Since < limit || (s.ProcessId != 0 && !isRunning(s.ProcessId))));
        if (gone > 0)
        {
            _askingThere.RemoveWhere(a => !_sessions.Exists(s => s.Agent == a.Agent && s.Id == a.Id));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Forgets everything about an agent that is no longer connected.</summary>
    public void Forget(AgentKind agent)
    {
        _askingThere.RemoveWhere(a => a.Agent == agent);
        if (_calls.RemoveAll(c => c.Session.Agent == agent) + _sessions.RemoveAll(s => s.Agent == agent) > 0)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private static AgentStatus StatusOf(AgentEventKind kind) => kind switch
    {
        AgentEventKind.Working => AgentStatus.Working,
        AgentEventKind.Asking => AgentStatus.Asking,
        AgentEventKind.AskingThere => AgentStatus.Asked,
        AgentEventKind.Finished => AgentStatus.YourTurn,
        _ => AgentStatus.Idle,
    };

    private void Drop(AgentEvent happened) => _calls.RemoveAll(c => c.Session.Agent == happened.Agent && c.Session.Id == happened.SessionId);
}
