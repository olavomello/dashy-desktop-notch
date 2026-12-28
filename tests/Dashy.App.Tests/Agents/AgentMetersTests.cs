using System.IO;
using Dashy.App.Agents;
using Dashy.App.Hosting;
using Dashy.Core.Agents;
using Dashy.Core.Tests;

namespace Dashy.App.Tests.Agents;

public sealed class AgentMetersTests : IDisposable
{
    private readonly ManualTime _time = new();
    private readonly List<AgentKind> _asked = [];
    private readonly AgentMeters _meters;
    private AgentKind[] _connected = [AgentKind.Codex, AgentKind.Claude];
    private Func<IReadOnlyList<AgentLimit>?> _answer;

    public AgentMetersTests()
    {
        _answer = () => [new(AgentLimitKind.Session, null, 40, _time.GetUtcNow().AddMinutes(30)), new(AgentLimitKind.Week, null, 10, null)];
        _meters = new(
            (agent, _) =>
            {
                _asked.Add(agent);
                return Task.FromResult(_answer());
            },
            () => _connected,
            _time,
            new ErrorLog(Path.Combine(Path.GetTempPath(), $"dashy-{Guid.NewGuid():N}.log")));
    }

    public void Dispose() => _meters.Dispose();

    [Fact]
    public async Task Asks_again_only_after_a_while()
    {
        await _meters.RefreshAsync();
        await _meters.RefreshAsync();
        Assert.Equal(2, _asked.Count);
        Assert.Equal([AgentKind.Claude, AgentKind.Codex], _meters.Current.Select(m => m.Agent));

        _time.Advance((int)AgentMeters.Fresh.TotalMilliseconds);
        await _meters.RefreshAsync();
        Assert.Equal(4, _asked.Count);
    }

    [Fact]
    public async Task Leaves_out_what_started_over_or_is_old()
    {
        await _meters.RefreshAsync();
        _time.Advance((int)TimeSpan.FromMinutes(31).TotalMilliseconds);
        Assert.All(_meters.Current, m => Assert.Equal(AgentLimitKind.Week, Assert.Single(m.Limits).Kind));

        _time.Advance((int)AgentMeters.Old.TotalMilliseconds);
        Assert.Empty(_meters.Current);
    }

    [Fact]
    public async Task Keeps_the_last_answer_when_one_fails()
    {
        await _meters.RefreshAsync();
        _time.Advance((int)AgentMeters.Fresh.TotalMilliseconds);
        _answer = () => throw new IOException("closed");
        await _meters.RefreshAsync();
        Assert.Equal(2, _meters.Current.Count);
    }

    [Fact]
    public async Task Forgets_an_agent_that_was_disconnected()
    {
        await _meters.RefreshAsync();
        _connected = [AgentKind.Codex];
        await _meters.RefreshAsync();
        Assert.Equal(AgentKind.Codex, Assert.Single(_meters.Current).Agent);
    }

    [Fact]
    public async Task Agents_without_limits_are_not_shown()
    {
        _answer = () => null;
        await _meters.RefreshAsync();
        Assert.Empty(_meters.Current);
    }

    [Fact]
    public void Meter_tells_the_fullest_limit()
    {
        var now = new DateTimeOffset(2026, 12, 27, 18, 0, 0, TimeSpan.Zero);
        var meter = new AgentMeter(AgentKind.Claude, [new(AgentLimitKind.Week, "Opus", 9, now.AddDays(3)), new(AgentLimitKind.Session, null, 99.6, null)], now);

        Assert.Equal(("Claude Code", "99%", "Session"), (meter.Agent, meter.Percent, meter.Caption));
        Assert.StartsWith("Claude Code\nWeek, Opus until Dec 30: 9% used\nSession: 99% used", meter.Tip, StringComparison.Ordinal);
    }
}
