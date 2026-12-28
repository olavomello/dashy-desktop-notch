namespace Dashy.Core.Agents;

public enum AgentAnswer
{
    /// <summary>Dashy does not decide, so the agent asks as it always does.</summary>
    None,
    Allow,
    Deny,
}

public static class AgentAnswers
{
    /// <summary>What a hook prints for the agent. Empty leaves the decision to the agent's own screen.</summary>
    public static string ToOutput(AgentAnswer answer, AgentKind agent) => answer switch
    {
        // Dashy never decides for it, and it takes no output at all for a failure.
        _ when agent == AgentKind.Gemini => "{}",
        AgentAnswer.Allow => Decision("""{"behavior":"allow"}"""),
        AgentAnswer.Deny => Decision("""{"behavior":"deny","message":"The user denied this in Dashy."}"""),
        _ => "",
    };

    private static string Decision(string decision) =>
        $$$"""{"hookSpecificOutput":{"hookEventName":"PermissionRequest","decision":{{{decision}}}}}""";
}
