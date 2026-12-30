using System.Text.Json;

namespace Dashy.Core.Agents;

/// <summary>A coding agent that can tell Dashy what it is doing.</summary>
public enum AgentKind
{
    Claude,
    Codex,
    Copilot,

    /// <summary>Through Antigravity, the coding agent of Google.</summary>
    Gemini,
}

public enum AgentEventKind
{
    Started,
    Working,
    Asking,

    /// <summary>It asked on its own screen, and the answer can only be given there.</summary>
    AskingThere,
    Finished,
    Ended,
}

/// <summary>Something an agent reported.</summary>
/// <param name="Folder">Where the session works.</param>
/// <param name="Request">What it asks for. Only when <see cref="AgentEventKind.Asking"/>.</param>
public sealed record AgentEvent(AgentKind Agent, AgentEventKind Kind, string SessionId, string Folder, AgentRequest? Request)
{
    /// <summary>The conversation in the app of the agent, when it runs there.</summary>
    public string? Chat { get; init; }

    /// <summary>Null when it is not something to show. The text comes from another program, so nothing in it is trusted.</summary>
    public static AgentEvent? Parse(AgentKind agent, string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (agent == AgentKind.Gemini)
            {
                return ReadGemini(root);
            }

            // Copilot writes it the second way in its notifications.
            if (root.ValueKind != JsonValueKind.Object || (Text(root, "session_id") ?? Text(root, "sessionId")) is not { Length: > 0 } session || KindOf(root) is not { } kind)
            {
                return null;
            }

            var request = kind == AgentEventKind.Asking ? AgentRequest.Read(root) : null;
            return new(agent, kind, session, Text(root, "cwd") ?? "", request) { Chat = AgentChatLink.Known(Text(root, AgentChatLink.Property)) };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static string? Text(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    /// <summary>Its helpers are conversations inside another one, so only the outer one counts.</summary>
    private static AgentEvent? ReadGemini(JsonElement root)
    {
        AgentEventKind? kind = Text(root, "hookEventName") switch
        {
            "SessionStart" => AgentEventKind.Started,
            "PreInvocation" => AgentEventKind.Working,
            "Stop" => AgentEventKind.Finished,
            _ => null,
        };
        return kind is { } known && Text(root, "conversationId") is { Length: > 0 } session && (Text(root, "rootConversationId") ?? session) == session
            ? new(AgentKind.Gemini, known, session, FolderOf(root), null)
            : null;
    }

    private static string FolderOf(JsonElement root) =>
        Text(root, "cwd") is { Length: > 0 } folder ? folder
        : root.TryGetProperty("workspacePaths", out var paths) && paths.ValueKind == JsonValueKind.Array
            && paths.EnumerateArray().FirstOrDefault() is { ValueKind: JsonValueKind.String } first ? first.GetString()!
        : "";

    private static AgentEventKind? KindOf(JsonElement root) => Text(root, "hook_event_name") switch
    {
        // Making room in the middle of a turn also counts as a start for them.
        "SessionStart" => Text(root, "source") == "compact" ? null : AgentEventKind.Started,
        "UserPromptSubmit" => AgentEventKind.Working,
        "PermissionRequest" => AgentEventKind.Asking,
        "Notification" => Text(root, "notification_type") is "permission_prompt" or "elicitation_dialog" ? AgentEventKind.AskingThere : null,
        "Stop" or "StopFailure" or "Interrupt" => AgentEventKind.Finished,
        "SessionEnd" => AgentEventKind.Ended,
        _ => null,
    };
}
