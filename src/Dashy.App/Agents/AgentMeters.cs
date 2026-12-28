using System.IO;
using Dashy.App.Hosting;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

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

    public event EventHandler? Changed;

    /// <summary>In the order of <see cref="AgentKind"/>, without limits that already started over.</summary>
    public IReadOnlyList<(AgentKind Agent, IReadOnlyList<AgentLimit> Limits)> Current
    {
        get
        {
            var now = time.GetUtcNow();
            return [.. _answers.Where(a => now - a.Value.At < Old)
                .OrderBy(a => a.Key)
                .Select(a => (a.Key, (IReadOnlyList<AgentLimit>)[.. a.Value.Limits.Where(l => l.ResetsAt is null || l.ResetsAt > now)]))
                .Where(a => a.Item2.Count > 0)];
        }
    }

    public Task RefreshAsync()
    {
        var now = time.GetUtcNow();
        var agents = connected().ToList();
        var gone = _answers.Keys.Except(agents).ToList();
        gone.ForEach(a => _answers.Remove(a));
        if (gone.Count > 0)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        var due = agents.Where(a => !_asked.TryGetValue(a, out var last) || now - last >= Fresh).ToList();
        due.ForEach(a => _asked[a] = now);
        return Task.WhenAll(due.Select(AskAsync));
    }

    public void Dispose()
    {
        _over.Cancel();
        _over.Dispose();
    }

    private async Task AskAsync(AgentKind agent)
    {
        try
        {
            if (await read(agent, _over.Token) is { } limits && !_over.IsCancellationRequested)
            {
                _answers[agent] = new(limits, time.GetUtcNow());
                Changed?.Invoke(this, EventArgs.Empty);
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
    }

    private sealed record Answer(IReadOnlyList<AgentLimit> Limits, DateTimeOffset At);
}
