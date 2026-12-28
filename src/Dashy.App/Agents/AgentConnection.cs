using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using Dashy.App.Hosting;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>Adds Dashy to the file where an agent keeps its hooks, and takes it out. Only when the user asks.</summary>
internal sealed class AgentConnection(AgentKind agent, string path, string program, ErrorLog log)
{
    private const string CopyEnding = ".before-dashy";

    /// <summary>The program next to this one that agents run.</summary>
    private static readonly string Helper = Path.Combine(AppContext.BaseDirectory, AgentHooks.HelperName);

    /// <summary>Raised when the user connected or disconnected it here.</summary>
    public event EventHandler? Changed;

    public AgentKind Agent => agent;

    /// <summary>False when the agent was never used on this computer.</summary>
    public bool IsFound => agent switch
    {
        // The older Gemini CLI uses the same folder, without a folder of Antigravity in it.
        AgentKind.Gemini => Directory.Exists(Home) && Directory.EnumerateDirectories(Home, "antigravity*").Any(),
        AgentKind.Copilot => Directory.Exists(Home),
        _ => Directory.Exists(Path.GetDirectoryName(path)),
    };

    /// <summary>True when the agent calls this copy of Dashy.</summary>
    public bool IsConnected => TryRead(out var json) && AgentHooks.IsConnected(json, agent, program);

    /// <summary>True when it calls any copy of Dashy, even one that is gone.</summary>
    public bool HasEntries => TryRead(out var json) && AgentHooks.HasEntries(json);

    /// <summary>For the agents that keep their hooks in a folder inside their own.</summary>
    private string Home => Path.GetDirectoryName(Path.GetDirectoryName(path))!;

    public static IReadOnlyList<AgentConnection> All(ErrorLog log) =>
    [
        new(AgentKind.Claude, Path.Combine(FolderOf("CLAUDE_CONFIG_DIR", ".claude"), "settings.json"), Helper, log),
        new(AgentKind.Codex, Path.Combine(FolderOf("CODEX_HOME", ".codex"), "hooks.json"), Helper, log),
        new(AgentKind.Copilot, Path.Combine(FolderOf("COPILOT_HOME", ".copilot"), "hooks", "dashy.json"), Helper, log),
        new(AgentKind.Gemini, Path.Combine(UserFolder(".gemini"), "config", "hooks.json"), Helper, log),
    ];

    /// <summary>Null on success, or what to tell the user.</summary>
    public string? Connect() => Tell(Change(json => AgentHooks.Connect(json, agent, program)));

    /// <summary>Null on success, or what to tell the user.</summary>
    public string? Disconnect() => Tell(AgentHooks.HasOwnFile(agent) ? Delete() : Change(json => AgentHooks.Disconnect(json ?? "")));

    private static string FolderOf(string variable, string usual) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } folder
            ? folder
            : UserFolder(usual);

    private static string UserFolder(string name) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), name);

    private bool TryRead(out string? json)
    {
        try
        {
            json = File.Exists(path) ? File.ReadAllText(path) : null;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Write("read hooks", e);
            json = null;
            return false;
        }
    }

    private string? Tell(string? problem)
    {
        if (problem is null)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return problem;
    }

    private string? Delete()
    {
        try
        {
            File.Delete(path);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Write("delete hooks", e);
            return Describe(Strings.AgentFileFailed);
        }
    }

    private string? Change(Func<string?, string> change)
    {
        // The file may be a link to one kept elsewhere, which must stay a link.
        var target = File.Exists(path) ? File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName ?? path : path;
        var next = $"{target}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            var before = File.Exists(target) ? File.ReadAllText(target) : null;
            File.WriteAllText(next, change(before), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            if (before is null)
            {
                File.Move(next, target);
            }
            else
            {
                // The copy is from before Dashy, so connecting again does not replace it.
                File.Replace(next, target, AgentHooks.HasEntries(before) ? null : target + CopyEnding);
            }

            return null;
        }
        catch (JsonException e)
        {
            log.Write("change hooks", e);
            return Describe(Strings.AgentFileUnknown);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Write("change hooks", e);
            File.Delete(next);
            return Describe(Strings.AgentFileFailed);
        }
    }

    private string Describe(string problem) => string.Format(CultureInfo.InvariantCulture, problem, path);
}
