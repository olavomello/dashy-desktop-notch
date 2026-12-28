using System.Globalization;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>How agents and what they do are described.</summary>
internal static class AgentText
{
    public static string NameOf(AgentKind agent) => agent switch
    {
        AgentKind.Claude => Strings.AgentClaude,
        AgentKind.Codex => Strings.AgentCodex,
        AgentKind.Copilot => Strings.AgentCopilot,
        AgentKind.Gemini => Strings.AgentGemini,
        _ => throw new ArgumentOutOfRangeException(nameof(agent), agent, null),
    };

    public static string StatusOf(AgentStatus status) => status switch
    {
        AgentStatus.Idle => Strings.AgentIdle,
        AgentStatus.Working => Strings.AgentWorking,
        AgentStatus.Asking => Strings.AgentAsking,
        AgentStatus.Asked => Strings.AgentAsked,
        AgentStatus.YourTurn => Strings.AgentYourTurn,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static string TitleOf(AgentCall call) => Format(
        call.Request.Kind switch
        {
            AgentRequestKind.Command => Strings.AgentAsksCommand,
            AgentRequestKind.Edit => Strings.AgentAsksEdit,
            AgentRequestKind.Question => Strings.AgentAsksQuestion,
            _ => Strings.AgentAsksOther,
        },
        NameOf(call.Session.Agent),
        call.Request.Tool);

    public static string NameOf(AgentLimit limit)
    {
        var name = limit.Kind switch
        {
            AgentLimitKind.Session => Strings.AgentLimitSession,
            AgentLimitKind.Week => Strings.AgentLimitWeek,
            AgentLimitKind.Month => Strings.AgentLimitMonth,
            AgentLimitKind.Chat => Strings.AgentLimitChat,
            AgentLimitKind.PremiumRequests => Strings.AgentLimitPremium,
            _ => throw new ArgumentOutOfRangeException(nameof(limit), limit.Kind, null),
        };
        return limit.Scope is null ? name : Format(Strings.AgentLimitScope, name, limit.Scope);
    }

    /// <summary>Rounded down, so only a limit that is really over says 100.</summary>
    public static string PercentOf(AgentLimit limit) => Format("{0}%", Math.Floor(limit.Used));

    /// <summary>The time when it is within a day, and the date otherwise. Null when unknown.</summary>
    public static string? ResetOf(AgentLimit limit, DateTimeOffset now) =>
        limit.ResetsAt?.ToLocalTime().ToString(limit.ResetsAt - now < TimeSpan.FromDays(1) ? "h:mm tt" : "MMM d", CultureInfo.InvariantCulture);

    public static string Waiting(int calls) => Format(Strings.AgentsWaiting, calls);

    public static string Format(string text, params object[] values) => string.Format(CultureInfo.InvariantCulture, text, values);
}
