using System.Text.Json;

namespace Dashy.Core.Agents;

/// <summary>A piece of what an agent answers to a question.</summary>
/// <param name="Text">What to add to the answer.</param>
/// <param name="IsOver">Nothing else comes.</param>
/// <param name="Problem">Why there is no answer, in the words of the agent. Empty when it gives none.</param>
public sealed record AgentReply(string Text = "", bool IsOver = false, string? Problem = null)
{
    private const int LongestProblem = 300;

    /// <summary>Reads one message of the program of an agent. Null when it is not part of the answer.</summary>
    public static AgentReply? Read(AgentKind agent, JsonElement message) => agent switch
    {
        AgentKind.Claude => ReadClaude(message),
        AgentKind.Codex => ReadCodex(message),
        AgentKind.Copilot => ReadCopilot(message),
        _ => throw new ArgumentOutOfRangeException(nameof(agent), agent, null),
    };

    private static AgentReply? ReadClaude(JsonElement message)
    {
        switch (AgentEvent.Text(message, "type"))
        {
            case "stream_event":
                var happened = Child(message, "event");
                return Words(AgentEvent.Text(happened, "type") == "content_block_delta" ? AgentEvent.Text(Child(happened, "delta"), "text") : null);
            case "result":
                return Child(message, "is_error").ValueKind == JsonValueKind.True ? Fail(AgentEvent.Text(message, "result")) : new(IsOver: true);
            default:
                return null;
        }
    }

    private static AgentReply? ReadCodex(JsonElement message)
    {
        var about = Child(message, "params");
        switch (AgentEvent.Text(message, "method"))
        {
            case "item/agentMessage/delta":
                return Words(AgentEvent.Text(about, "delta"));
            case "turn/completed":
                var turn = Child(about, "turn");
                return AgentEvent.Text(turn, "status") == "completed" ? new(IsOver: true) : Fail(AgentEvent.Text(Child(turn, "error"), "message"));
            default:
                return null;
        }
    }

    private static AgentReply? ReadCopilot(JsonElement message)
    {
        if (AgentEvent.Text(message, "method") != "session.event")
        {
            return null;
        }

        var happened = Child(Child(message, "params"), "event");
        var data = Child(happened, "data");
        return AgentEvent.Text(happened, "type") switch
        {
            "assistant.message_delta" => Words(AgentEvent.Text(data, "deltaContent")),
            "session.error" => Fail(AgentEvent.Text(data, "message")),
            "session.idle" => new(IsOver: true),
            _ => null,
        };
    }

    private static AgentReply? Words(string? text) => text is null ? null : new(Text: text);

    private static AgentReply Fail(string? problem)
    {
        var text = AgentRequest.Reveal((problem ?? "").Trim());
        return new(IsOver: true, Problem: text.Length > LongestProblem ? text[..LongestProblem] + "…" : text);
    }

    private static JsonElement Child(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) ? value : default;
}
