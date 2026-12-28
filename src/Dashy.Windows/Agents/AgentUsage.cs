using System.ComponentModel;
using System.Text.Json;
using Dashy.Core.Agents;

namespace Dashy.Windows.Agents;

/// <summary>
/// Asks the program of an agent how much of the plan is used. The program uses its own sign-in, which Dashy never
/// sees, and none of these questions reaches a model or counts against the plan.
/// </summary>
/// <param name="folder">Where the programs run. They must find no project there.</param>
public sealed class AgentUsage(string folder, TimeProvider time)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>Null when the agent has no program on this computer, or no known way to tell.</summary>
    /// <exception cref="IOException">The program did not answer as expected.</exception>
    public async Task<IReadOnlyList<AgentLimit>?> ReadAsync(AgentKind agent, CancellationToken cancel)
    {
        if (agent == AgentKind.Gemini || AgentProgram.Find(agent) is not { } program)
        {
            return null;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(Patience);
        try
        {
            using var running = new AgentProgram(program, agent, ArgumentsOf(agent), folder);
            return await AskAsync(running, agent, limit.Token).ConfigureAwait(false);
        }
        catch (Exception e) when (e is JsonException or Win32Exception or InvalidOperationException || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            throw new IOException($"No usage from {agent}.", e);
        }
    }

    private static string[] ArgumentsOf(AgentKind agent) => agent switch
    {
        // Without the settings of the user, so no hook runs. The lightest model is only a guard: the command uses none.
        AgentKind.Claude => ["-p", "/usage", "--output-format", "json", "--no-session-persistence", "--strict-mcp-config", "--setting-sources", "local", "--model", "haiku"],
        AgentKind.Codex => ["app-server"],
        AgentKind.Copilot => ["--headless", "--stdio", "--no-auto-update", "--log-level", "none"],
        _ => throw new ArgumentOutOfRangeException(nameof(agent), agent, null),
    };

    private async Task<IReadOnlyList<AgentLimit>> AskAsync(AgentProgram program, AgentKind agent, CancellationToken cancel)
    {
        switch (agent)
        {
            case AgentKind.Claude:
                program.EndInput();
                return AgentLimit.ReadClaude(await program.ReadAllAsync(cancel).ConfigureAwait(false), time.GetUtcNow());

            case AgentKind.Codex:
                await program.GreetAsync(cancel).ConfigureAwait(false);
                return AgentLimit.ReadCodex(await program.AskAsync(2, "account/rateLimits/read", null, cancel).ConfigureAwait(false));

            default:
                return AgentLimit.ReadCopilot(await program.AskAsync(1, "account.getQuota", new { }, cancel).ConfigureAwait(false));
        }
    }
}
