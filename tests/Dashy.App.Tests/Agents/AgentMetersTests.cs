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
        Assert.All(_meters.Current, m => Assert.Empty(m.Limits));
    }

    [Fact]
    public async Task Keeps_the_last_answer_when_one_fails()
    {
        await _meters.RefreshAsync();
        _time.Advance((int)AgentMeters.Fresh.TotalMilliseconds);
        _answer = () => throw new IOException("closed");
        await _meters.RefreshAsync();
        Assert.All(_meters.Current, m => Assert.NotEmpty(m.Limits));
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
    public async Task Agents_without_limits_are_shown_as_connected()
    {
        _answer = () => null;
        await _meters.RefreshAsync();

        Assert.Equal(2, _meters.Current.Count);
        var meter = new AgentMeter(_meters.Current[0], _time.GetUtcNow());
        Assert.Equal((false, false, "Connected"), (meter.HasLimit, meter.IsChecking, meter.Caption));
    }

    [Fact]
    public async Task Shows_an_agent_at_once_while_it_is_asked()
    {
        var answer = new TaskCompletionSource<IReadOnlyList<AgentLimit>?>();
        using var meters = new AgentMeters((_, _) => answer.Task, () => [AgentKind.Copilot], _time, new ErrorLog(Path.Combine(Path.GetTempPath(), $"dashy-{Guid.NewGuid():N}.log")));
        var refreshing = meters.RefreshAsync();
        Assert.Equal("Checking…", new AgentMeter(Assert.Single(meters.Current), _time.GetUtcNow()).Caption);

        answer.SetResult([new(AgentLimitKind.Month, null, 12, null)]);
        await refreshing;
        Assert.Equal("12%", new AgentMeter(Assert.Single(meters.Current), _time.GetUtcNow()).Percent);
    }

    [Fact]
    public async Task Asks_at_once_an_agent_that_was_connected_again()
    {
        _connected = [AgentKind.Codex];
        await _meters.RefreshAsync();
        _connected = [];
        await _meters.RefreshAsync();
        _connected = [AgentKind.Codex];
        await _meters.RefreshAsync();

        Assert.Equal(2, _asked.Count);
        Assert.NotEmpty(Assert.Single(_meters.Current).Limits);
    }

    [Fact]
    public void Meter_tells_the_fullest_limit()
    {
        var now = new DateTimeOffset(2026, 12, 27, 18, 0, 0, TimeSpan.Zero);
        var meter = new AgentMeter(new(AgentKind.Claude, [new(AgentLimitKind.Week, "Opus", 9, now.AddDays(3)), new(AgentLimitKind.Session, null, 99.6, null)], false), now);

        Assert.Equal(("Claude Code", "99%", "Session"), (meter.Agent, meter.Percent, meter.Caption));
        Assert.StartsWith("Claude Code\nWeek, Opus until Dec 30: 9% used\nSession: 99% used", meter.Tip, StringComparison.Ordinal);
    }
}
