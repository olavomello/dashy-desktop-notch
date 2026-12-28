using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>Holds each request until the user answers it. It never answers by itself. Call it from one thread.</summary>
internal sealed class AgentDesk(AgentBoard board, TimeProvider time)
{
    /// <summary>Then the agent asks on its own screen, since the user may be looking there.</summary>
    public static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    private readonly Dictionary<Guid, TaskCompletionSource<AgentAnswer>> _waiting = [];
    private bool _isReachable = true;

    /// <summary>Raised for each request that waits for the user.</summary>
    public event EventHandler? Called;

    /// <summary>False while the notch cannot be seen, so requests go straight to the agent's own screen.</summary>
    public bool IsReachable
    {
        get => _isReachable;
        set
        {
            _isReachable = value;
            if (!value)
            {
                foreach (var call in board.Calls.ToList())
                {
                    Answer(call, AgentAnswer.None);
                }
            }
        }
    }

    /// <param name="gone">Ends when the agent stops waiting, such as when the user answers on its own screen.</param>
    public async Task<AgentAnswer> ReceiveAsync(AgentEvent happened, int process, CancellationToken gone)
    {
        var call = board.Receive(happened, process);
        foreach (var id in _waiting.Keys.Except(board.Calls.Select(c => c.Id)).ToList())
        {
            Release(id, AgentAnswer.None);
        }

        if (call is null)
        {
            return AgentAnswer.None;
        }

        if (!IsReachable)
        {
            board.Settle(call, AgentStatus.Asked);
            return AgentAnswer.None;
        }

        var answer = new TaskCompletionSource<AgentAnswer>();
        _waiting.Add(call.Id, answer);
        Called?.Invoke(this, EventArgs.Empty);
        using var over = CancellationTokenSource.CreateLinkedTokenSource(gone);
        var limit = Task.Delay(Wait, time, over.Token);
        if (await Task.WhenAny(answer.Task, limit) == limit)
        {
            Release(call.Id, AgentAnswer.None);
            board.Settle(call, gone.IsCancellationRequested ? AgentStatus.Working : AgentStatus.Asked);
        }

        await over.CancelAsync();
        return await answer.Task;
    }

    /// <param name="answer"><see cref="AgentAnswer.None"/> sends the question to the agent's own screen.</param>
    public void Answer(AgentCall call, AgentAnswer answer)
    {
        if (answer != AgentAnswer.None && !call.Request.CanDecide)
        {
            throw new InvalidOperationException("This request cannot be decided here.");
        }

        if (Release(call.Id, answer))
        {
            board.Settle(call, answer == AgentAnswer.None ? AgentStatus.Asked : AgentStatus.Working);
        }
    }

    /// <summary>Its requests go back to its own screen, and its sessions leave.</summary>
    public void Forget(AgentKind agent)
    {
        foreach (var call in board.Calls.Where(c => c.Session.Agent == agent).ToList())
        {
            Answer(call, AgentAnswer.None);
        }

        board.Forget(agent);
    }

    private bool Release(Guid id, AgentAnswer answer) => _waiting.Remove(id, out var waiting) && waiting.TrySetResult(answer);
}
