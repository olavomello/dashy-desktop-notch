using System.Text;
using System.Text.RegularExpressions;

namespace Dashy.Core.Agents;

/// <summary>Links that open the exact conversation in the app where it runs.</summary>
public static partial class AgentChatLink
{
    /// <summary>Where the app of Claude tells its agent, and so our helper, which conversation it is.</summary>
    public const string Variable = "CLAUDE_CODE_HOST_SESSION_ID";

    /// <summary>The program of the app where Codex runs. In a terminal it is another one.</summary>
    public const string CodexApp = "ChatGPT.exe";

    internal const string Property = "dashy_chat";

    /// <param name="isInApp">The session runs in the app of the agent, and not in a terminal or an editor.</param>
    /// <returns>Null when only its window can be shown.</returns>
    public static Uri? For(AgentSession session, bool isInApp) => session.Agent switch
    {
        AgentKind.Claude when session.Chat is { } chat => new($"claude://code/continue?session={chat}"),
        AgentKind.Codex when isInApp && Guid.TryParseExact(session.Id, "D", out var thread) => new($"codex://threads/{thread:D}"),
        _ => null,
    };

    /// <summary>Adds the conversation to an event. What the agent wrote stays as it is, byte by byte.</summary>
    public static byte[] AddTo(byte[] json, string? chat)
    {
        var end = json.AsSpan().TrimEnd(" \t\r\n"u8);
        return Known(chat) is { } known && end is [.., (byte)'}']
            ? [.. end[..^1], .. Encoding.UTF8.GetBytes($",\"{Property}\":\"{known}\"}}")]
            : json;
    }

    /// <summary>Null unless it looks like a conversation, since it ends up in a link.</summary>
    internal static string? Known(string? chat) => chat is not null && Chat().IsMatch(chat) ? chat : null;

    [GeneratedRegex(@"\Alocal_[A-Za-z0-9-]{1,64}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Chat();
}
