using Dashy.App.Clips;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>One session in the list.</summary>
internal sealed class AgentRow(AgentSession session, DateTimeOffset now)
{
    public AgentSession Session => session;

    public string Agent { get; } = AgentText.NameOf(session.Agent);

    public string Project => session.Project is { Length: > 0 } project ? project : Agent;

    public string Folder => AgentRequest.Reveal(session.Folder);

    public string Status { get; } = AgentText.StatusOf(session.Status);

    public string Age { get; } = ClipText.AgeOf(session.Since, now);

    public bool NeedsUser => session.Status is AgentStatus.Asking or AgentStatus.Asked or AgentStatus.YourTurn;

    public string AccessibleName => $"{Agent}, {Project}, {Status}, {Age}";
}
