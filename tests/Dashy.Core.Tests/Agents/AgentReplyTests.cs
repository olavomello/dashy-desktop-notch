using System.Text.Json;
using Dashy.Core.Agents;

namespace Dashy.Core.Tests.Agents;

public class AgentReplyTests
{
    [Theory]
    [InlineData(AgentKind.Claude, """{"type":"stream_event","event":{"type":"content_block_delta","delta":{"type":"text_delta","text":"Hi "}}}""")]
    [InlineData(AgentKind.Codex, """{"method":"item/agentMessage/delta","params":{"delta":"Hi "}}""")]
    [InlineData(AgentKind.Copilot, """{"method":"session.event","params":{"event":{"type":"assistant.message_delta","data":{"deltaContent":"Hi "}}}}""")]
    public void Reads_a_piece_of_the_answer(AgentKind agent, string json) => Assert.Equal(new AgentReply("Hi "), Read(agent, json));

    [Theory]
    [InlineData(AgentKind.Claude, """{"type":"result","is_error":false,"result":"Hi there"}""")]
    [InlineData(AgentKind.Codex, """{"method":"turn/completed","params":{"turn":{"status":"completed","error":null}}}""")]
    [InlineData(AgentKind.Copilot, """{"method":"session.event","params":{"event":{"type":"session.idle","data":{}}}}""")]
    public void Knows_when_the_answer_is_over(AgentKind agent, string json) => Assert.Equal(new AgentReply(IsOver: true), Read(agent, json));

    [Theory]
    [InlineData(AgentKind.Claude, """{"type":"result","is_error":true,"result":" Not logged in "}""")]
    [InlineData(AgentKind.Codex, """{"method":"turn/completed","params":{"turn":{"status":"failed","error":{"message":"Not logged in"}}}}""")]
    [InlineData(AgentKind.Copilot, """{"method":"session.event","params":{"event":{"type":"session.error","data":{"message":"Not logged in"}}}}""")]
    public void Tells_the_problem_of_the_agent(AgentKind agent, string json) =>
        Assert.Equal(new AgentReply(IsOver: true, Problem: "Not logged in"), Read(agent, json));

    [Fact]
    public void An_interrupted_turn_without_a_reason_is_still_a_problem() =>
        Assert.Equal("", Read(AgentKind.Codex, """{"method":"turn/completed","params":{"turn":{"status":"interrupted","error":null}}}""")?.Problem);

    [Fact]
    public void A_long_problem_is_cut()
    {
        var reply = Read(AgentKind.Claude, JsonSerializer.Serialize(new { type = "result", is_error = true, result = new string('x', 5000) }));

        Assert.Equal(301, reply?.Problem?.Length);
    }

    [Theory]
    [InlineData(AgentKind.Claude, """{"type":"stream_event","event":{"type":"content_block_delta","delta":{"type":"thinking_delta","thinking":"Hmm"}}}""")]
    [InlineData(AgentKind.Claude, """{"type":"system","subtype":"init"}""")]
    [InlineData(AgentKind.Codex, """{"id":4,"result":{}}""")]
    [InlineData(AgentKind.Codex, """{"method":7,"params":[]}""")]
    [InlineData(AgentKind.Copilot, """{"method":"session.event","params":{"event":"odd"}}""")]
    [InlineData(AgentKind.Copilot, """{"method":"session.lifecycle","params":{}}""")]
    [InlineData(AgentKind.Claude, "[1]")]
    public void Ignores_the_rest(AgentKind agent, string json) => Assert.Null(Read(agent, json));

    private static AgentReply? Read(AgentKind agent, string json)
    {
        using var message = JsonDocument.Parse(json);
        return AgentReply.Read(agent, message.RootElement);
    }
}
