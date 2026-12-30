using System.Text;
using Dashy.Core.Agents;
using Dashy.Core.Storage;
using Dashy.Windows.Agents;

namespace Dashy.Hook;

/// <summary>
/// What an agent runs to talk to Dashy. It passes the event on to the open Dashy and prints the user's answer. With no
/// answer it prints nothing, and the agent asks as it always does.
/// </summary>
internal static class Program
{
    /// <summary>How long to look for Dashy, which may be closed.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMilliseconds(300);

    public static void Main(string[] args)
    {
        try
        {
            if (Environment.GetEnvironmentVariable(AgentHooks.QuietVariable) is null && args is [var name] && Enum.TryParse<AgentKind>(name, ignoreCase: true, out var agent) && Read() is { } json)
            {
                var chat = agent == AgentKind.Claude ? Environment.GetEnvironmentVariable(AgentChatLink.Variable) : null;
                var output = AgentAnswers.ToOutput(AgentPipe.Send(AgentPipe.NameFor(DataFolder.Path), agent, AgentChatLink.AddTo(json, chat), Patience), agent);
                using var stream = Console.OpenStandardOutput();
                stream.Write(Encoding.UTF8.GetBytes(output));
            }
        }
        catch (IOException)
        {
            // The agent is gone, so there is nobody to answer.
        }
    }

    /// <summary>Null when it is too long.</summary>
    private static byte[]? Read()
    {
        using var input = Console.OpenStandardInput();
        using var json = new MemoryStream();
        var buffer = new byte[64 * 1024];
        while (input.Read(buffer) is var count and > 0)
        {
            if (json.Length + count > AgentPipe.MaxEvent)
            {
                return null;
            }

            json.Write(buffer, 0, count);
        }

        return json.ToArray();
    }
}
