using Dashy.App.Agents;
using Dashy.Core.Agents;
using Dashy.Core.Tests;

namespace Dashy.App.Tests.Agents;

public sealed class AgentDeskTests : IDisposable
{
    private readonly CancellationTokenSource _gone = new();
    private readonly ManualTime _time = new();
    private readonly AgentBoard _board;
    private readonly AgentDesk _desk;
    private int _calls;

    public AgentDeskTests()
    {
        _board = new AgentBoard(_time);
        _desk = new AgentDesk(_board, _time);
        _desk.Called += (_, _) => _calls++;
    }

    public void Dispose() => _gone.Dispose();

    [Theory]
    [InlineData(AgentAnswer.Allow, AgentStatus.Working)]
    [InlineData(AgentAnswer.Deny, AgentStatus.Working)]
    [InlineData(AgentAnswer.None, AgentStatus.Asked)]
    public async Task Waits_for_the_user(AgentAnswer answer, AgentStatus after)
    {
        var asking = Ask();
        Assert.False(asking.IsCompleted);
        Assert.Equal(1, _calls);

        _desk.Answer(_board.Calls[0], answer);

        Assert.Equal(answer, await asking);
        Assert.Equal(after, Assert.Single(_board.Sessions).Status);
        Assert.Empty(_board.Calls);
    }

    [Fact]
    public async Task Lets_go_of_an_agent_that_was_disconnected()
    {
        var asking = Ask();
        foreach (var other in Enum.GetValues<AgentKind>().Except([_board.Sessions[0].Agent]))
        {
            _desk.Forget(other);
        }

        Assert.False(asking.IsCompleted);
        _desk.Forget(_board.Sessions[0].Agent);

        Assert.Equal(AgentAnswer.None, await asking);
        Assert.Empty(_board.Sessions);
        Assert.Equal(0, _board.Waiting);
    }

    [Fact]
    public async Task Never_allows_without_the_user()
    {
        var asking = Ask();
        _time.Advance((int)AgentDesk.Wait.TotalMilliseconds);

        Assert.Equal(AgentAnswer.None, await asking);
        Assert.Equal(AgentStatus.Asked, Assert.Single(_board.Sessions).Status);
    }

    [Fact]
    public async Task Lets_go_when_it_was_answered_elsewhere()
    {
        var first = Ask();
        await _gone.CancelAsync();
        Assert.Equal(AgentAnswer.None, await first);
        Assert.Empty(_board.Calls);
    }

    [Fact]
    public async Task Lets_go_when_the_session_moved_on()
    {
        var second = Ask();
        await _desk.ReceiveAsync(new(AgentKind.Claude, AgentEventKind.Finished, "s", "", null), 0, _gone.Token);
        Assert.Equal(AgentAnswer.None, await second);
    }

    [Fact]
    public async Task Sends_requests_to_the_agent_while_the_notch_is_hidden()
    {
        var before = Ask();
        _desk.IsReachable = false;

        Assert.Equal(AgentAnswer.None, await before);
        Assert.Equal(AgentAnswer.None, await Ask());
        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Refuses_to_decide_what_it_cannot_show()
    {
        _ = Ask(canDecide: false);

        Assert.Throws<InvalidOperationException>(() => _desk.Answer(_board.Calls[0], AgentAnswer.Allow));
        Assert.Single(_board.Calls);
    }

    private Task<AgentAnswer> Ask(bool canDecide = true) =>
        _desk.ReceiveAsync(new(AgentKind.Claude, AgentEventKind.Asking, "s", "", new(AgentRequestKind.Command, "Bash", "ls", canDecide)), 0, _gone.Token);
}
