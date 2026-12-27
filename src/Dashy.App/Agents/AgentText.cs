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

    public static string Waiting(int calls) => Format(Strings.AgentsWaiting, calls);

    private static string Format(string text, params object[] values) => string.Format(CultureInfo.InvariantCulture, text, values);
}
