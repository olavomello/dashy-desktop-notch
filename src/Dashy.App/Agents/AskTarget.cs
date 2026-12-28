using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>Who a question can go to: the program of an agent, or a site where the user pastes it.</summary>
internal sealed record AskTarget(string Name, AgentKind? Agent, Uri? Site)
{
    public static IReadOnlyList<AskTarget> All(Func<AgentKind, bool> isInstalled) =>
    [
        .. new AskTarget[]
        {
            new(Strings.AskClaude, AgentKind.Claude, null),
            new(Strings.AgentCodex, AgentKind.Codex, null),
            new(Strings.AgentCopilot, AgentKind.Copilot, null),
        }.Where(t => isInstalled(t.Agent!.Value)),
        new(Strings.AskChatGpt, null, new Uri("https://chatgpt.com/")),
        new(Strings.AskGemini, null, new Uri("https://gemini.google.com/app")),
    ];
}
