using System.IO;
using Dashy.App.Hosting;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <param name="Limits">Empty while nothing is known.</param>
/// <param name="IsChecking">True while the agent is being asked.</param>
internal sealed record AgentPlan(AgentKind Agent, IReadOnlyList<AgentLimit> Limits, bool IsChecking);

/// <summary>Keeps how much of each plan is used. Asks only when somebody looks. Call it from one thread.</summary>
/// <param name="read">Null when the agent has nothing to tell.</param>
internal sealed class AgentMeters(
    Func<AgentKind, CancellationToken, Task<IReadOnlyList<AgentLimit>?>> read, Func<IEnumerable<AgentKind>> connected, TimeProvider time, ErrorLog log) : IDisposable
{
    /// <summary>How long an answer is good for.</summary>
    public static readonly TimeSpan Fresh = TimeSpan.FromMinutes(5);

    /// <summary>After this long without a new answer, the old one says nothing.</summary>
    public static readonly TimeSpan Old = TimeSpan.FromHours(1);

    private readonly CancellationTokenSource _over = new();
    private readonly Dictionary<AgentKind, DateTimeOffset> _asked = [];
    private readonly Dictionary<AgentKind, Answer> _answers = [];
    private readonly HashSet<AgentKind> _asking = [];
    private List<AgentKind> _agents = [];

    public event EventHandler? Changed;

    /// <summary>Every connected agent, in the order of <see cref="AgentKind"/>, without limits that already started over.</summary>
    public IReadOnlyList<AgentPlan> Current
    {
        get
        {
            var now = time.GetUtcNow();
            return [.. _agents.Order().Select(a => new AgentPlan(a, LimitsOf(a, now), _asking.Contains(a)))];
        }
    }

    public Task RefreshAsync()
    {
        var now = time.GetUtcNow();
        _agents = [.. connected()];
        foreach (var gone in _asked.Keys.Except(_agents).ToList())
        {
            // Connected again, it is asked again at once.
            _asked.Remove(gone);
            _answers.Remove(gone);
        }

        var due = _agents.Where(a => !_asking.Contains(a) && (!_asked.TryGetValue(a, out var last) || now - last >= Fresh)).ToList();
        due.ForEach(a => _asked[a] = now);
        _asking.UnionWith(due);
        Changed?.Invoke(this, EventArgs.Empty);
        return Task.WhenAll(due.Select(AskAsync));
    }

    public void Dispose()
    {
        _over.Cancel();
        _over.Dispose();
    }

    private IReadOnlyList<AgentLimit> LimitsOf(AgentKind agent, DateTimeOffset now) =>
        _answers.TryGetValue(agent, out var answer) && now - answer.At < Old ? [.. answer.Limits.Where(l => l.ResetsAt is null || l.ResetsAt > now)] : [];

    private async Task AskAsync(AgentKind agent)
    {
        try
        {
            if (await read(agent, _over.Token) is { } limits && _agents.Contains(agent))
            {
                _answers[agent] = new(limits, time.GetUtcNow());
            }
        }
        catch (OperationCanceledException)
        {
            // Dashy is closing.
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Write($"usage of {agent}", e.InnerException ?? e);
        }
        finally
        {
            _asking.Remove(agent);
        }

        if (!_over.IsCancellationRequested)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed record Answer(IReadOnlyList<AgentLimit> Limits, DateTimeOffset At);
}
