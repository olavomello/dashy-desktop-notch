using Dashy.Core.Agents;

namespace Dashy.Core.Tests.Agents;

public class AgentBoardTests
{
    private static readonly AgentRequest Command = new(AgentRequestKind.Command, "Bash", "ls", CanDecide: true);
    private readonly ManualTime _time = new();
    private readonly AgentBoard _board;

    public AgentBoardTests() => _board = new AgentBoard(_time);

    [Fact]
    public void Question_on_another_screen_is_noticed_for_a_moment()
    {
        Report("a", AgentEventKind.AskingThere);
        Assert.Equal(AgentStatus.Asked, Only.Status);
        Assert.Empty(_board.Calls);
        Assert.Equal(1, _board.Waiting);

        _time.Advance((int)AgentBoard.Noticed.TotalMilliseconds);
        Assert.Equal(0, _board.Waiting);

        Report("a", AgentEventKind.AskingThere);
        Assert.Equal(1, _board.Waiting);
        Report("a", AgentEventKind.Finished);
        Assert.Equal(0, _board.Waiting);
    }

    [Fact]
    public void Follows_a_session_from_start_to_end()
    {
        Report("a", AgentEventKind.Started);
        Assert.Equal((AgentStatus.Idle, "api"), (Only.Status, Only.Project));
        Report("a", AgentEventKind.Working);
        Assert.Equal(AgentStatus.Working, Only.Status);
        Report("a", AgentEventKind.Finished);
        Assert.Equal(AgentStatus.YourTurn, Only.Status);
        Report("a", AgentEventKind.Ended);
        Assert.Empty(_board.Sessions);
    }

    [Fact]
    public void Those_that_need_the_user_come_first()
    {
        Ask("asks");
        _time.Advance(1000);
        Report("done", AgentEventKind.Finished);
        _time.Advance(1000);
        Report("works", AgentEventKind.Working);

        Assert.Equal(["asks", "done", "works"], _board.Sessions.Select(s => s.Id));
    }

    [Fact]
    public void An_answer_lets_the_session_go_on()
    {
        var call = Ask("a");

        _board.Settle(call, AgentStatus.Working);

        Assert.Empty(_board.Calls);
        Assert.Equal(AgentStatus.Working, Only.Status);
    }

    [Fact]
    public void Still_asks_while_another_request_of_the_session_waits()
    {
        var first = Ask("a");
        var second = Ask("a");

        _board.Settle(first, AgentStatus.Working);

        Assert.Equal(second.Id, Assert.Single(_board.Calls).Id);
        Assert.Equal(AgentStatus.Asking, Only.Status);
    }

    [Fact]
    public void A_request_answered_elsewhere_goes_away()
    {
        var call = Ask("a");
        Report("a", AgentEventKind.Finished);

        Assert.Empty(_board.Calls);
        _board.Settle(call, AgentStatus.Working);
        Assert.Equal(AgentStatus.YourTurn, Only.Status);
    }

    [Fact]
    public void A_start_that_arrives_late_changes_nothing()
    {
        Report("a", AgentEventKind.Working);
        Report("a", AgentEventKind.Started);
        Assert.Equal(AgentStatus.Working, Only.Status);

        Ask("a");
        Report("a", AgentEventKind.Started);
        Assert.Single(_board.Calls);
        Assert.Equal(AgentStatus.Asking, Only.Status);
    }

    [Fact]
    public void Same_id_in_two_agents_is_two_sessions()
    {
        Report("a", AgentEventKind.Working);
        _board.Receive(new(AgentKind.Codex, AgentEventKind.Working, "a", "", null), 0);

        Assert.Equal(2, _board.Sessions.Count);
    }

    [Fact]
    public void Forgets_sessions_that_closed_without_telling()
    {
        _board.Receive(new(AgentKind.Claude, AgentEventKind.Working, "gone", "", null), 7);
        _board.Receive(new(AgentKind.Claude, AgentEventKind.Working, "here", "", null), 8);

        _board.Sweep(process => process == 8);
        Assert.Equal("here", Only.Id);

        _time.Advance((int)AgentBoard.Forgotten.TotalMilliseconds + 1);
        _board.Sweep(_ => true);
        Assert.Empty(_board.Sessions);
    }

    [Fact]
    public void Keeps_a_limited_number_of_sessions()
    {
        for (var i = 0; i <= AgentBoard.MaxSessions; i++)
        {
            Report($"{i}", AgentEventKind.Working);
            _time.Advance(1);
        }

        Assert.Equal(AgentBoard.MaxSessions, _board.Sessions.Count);
        Assert.DoesNotContain(_board.Sessions, s => s.Id == "0");
    }

    private AgentSession Only => Assert.Single(_board.Sessions);

    private void Report(string id, AgentEventKind kind) => _board.Receive(new(AgentKind.Claude, kind, id, @"D:\Work\api\", null), 0);

    private AgentCall Ask(string id) => _board.Receive(new(AgentKind.Claude, AgentEventKind.Asking, id, @"D:\Work\api", Command), 0)!;
}
