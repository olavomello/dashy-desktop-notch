using Dashy.App.Agents;
using Dashy.Core.Agents;

namespace Dashy.App.Settings;

/// <summary>One agent as the settings show it.</summary>
internal sealed class AgentChoice(AgentConnection connection)
{
    private readonly bool _isConnected = connection.IsConnected;
    private readonly bool _hasEntries = connection.HasEntries;

    public AgentConnection Connection => connection;

    public string Name { get; } = AgentText.NameOf(connection.Agent);

    public string Status => !CanAct ? connection.Agent == AgentKind.Gemini ? Strings.AgentGeminiNeeds : Strings.AgentNotFound : _isConnected ? Strings.AgentConnected : Strings.AgentNotConnected;

    public string Action => _hasEntries ? Strings.Disconnect : Strings.AgentConnect;

    public string ActionName => $"{Action} {Name}";

    public bool CanAct { get; } = connection.IsFound;
}
