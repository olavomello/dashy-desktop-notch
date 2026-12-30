using System.Text;
using Dashy.Core.Agents;

namespace Dashy.Core.Tests.Agents;

public class AgentChatLinkTests
{
    private const string Chat = "local_6caad5cc-1a17-434a-8262-67ede98aa11e";
    private const string Thread = "01a28022-1b91-7422-a917-260b5bd82176";
    private const string Working = """{"session_id":"s","hook_event_name":"UserPromptSubmit"}""";

    [Fact]
    public void Leads_to_the_chat_that_the_event_came_from()
    {
        var board = new AgentBoard(TimeProvider.System);
        board.Receive(Read(Working, Chat), 7);

        // Later news may come without it.
        board.Receive(Read(Working, null), 7);

        Assert.Equal($"claude://code/continue?session={Chat}", AgentChatLink.For(Assert.Single(board.Sessions), isInApp: false)?.AbsoluteUri);
    }

    [Theory]
    [InlineData(AgentKind.Codex, Thread, true, $"codex://threads/{Thread}")]
    [InlineData(AgentKind.Codex, Thread, false, null)]
    [InlineData(AgentKind.Codex, "new?prompt=x", true, null)]
    [InlineData(AgentKind.Claude, Thread, true, null)]
    [InlineData(AgentKind.Copilot, Thread, true, null)]
    [InlineData(AgentKind.Gemini, Thread, true, null)]
    public void Leads_only_where_an_app_can_open_it(AgentKind agent, string id, bool isInApp, string? expected) => Assert.Equal(
        expected, AgentChatLink.For(new(agent, id, "", AgentStatus.Idle, default, 0), isInApp)?.AbsoluteUri);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("last")]
    [InlineData("local_a&q=x")]
    [InlineData("local_a\n")]
    [InlineData("local_a\"}")]
    public void Takes_nothing_else_for_a_chat(string? chat)
    {
        var json = Encoding.UTF8.GetBytes(Working);

        Assert.Same(json, AgentChatLink.AddTo(json, chat));
    }

    [Fact]
    public void Does_not_trust_a_chat_written_by_somebody_else() => Assert.Null(
        AgentEvent.Parse(AgentKind.Claude, """{"session_id":"s","hook_event_name":"Stop","dashy_chat":"last&source=x"}""")!.Chat);

    [Theory]
    [InlineData("""{"a":"é \u202e }"}""", """{"a":"é \u202e }","dashy_chat":"local_a"}""")]
    [InlineData("{\"a\":1}\r\n", """{"a":1,"dashy_chat":"local_a"}""")]
    [InlineData("nonsense", "nonsense")]
    public void Keeps_what_the_agent_wrote(string json, string expected) =>
        Assert.Equal(expected, Encoding.UTF8.GetString(AgentChatLink.AddTo(Encoding.UTF8.GetBytes(json), "local_a")));

    private static AgentEvent Read(string json, string? chat) =>
        AgentEvent.Parse(AgentKind.Claude, Encoding.UTF8.GetString(AgentChatLink.AddTo(Encoding.UTF8.GetBytes(json), chat)))!;
}
