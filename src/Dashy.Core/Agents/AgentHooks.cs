using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dashy.Core.Agents;

/// <summary>
/// The entries that make an agent call Dashy, inside the file where it keeps its hooks.
/// Everything else in the file is kept as it is. Copilot reads every file of a folder, so there Dashy has its own.
/// </summary>
public static class AgentHooks
{
    /// <summary>The program that agents run to talk to Dashy.</summary>
    public const string HelperName = "Dashy.Hook.exe";

    /// <summary>Set for the agents that Dashy itself starts, so their hooks do not report back.</summary>
    public const string QuietVariable = "DASHY_QUIET";

    /// <summary>In seconds. A little more than Dashy ever waits for the user.</summary>
    private const int LongestAnswer = 90;

    /// <summary>In seconds. Copilot and Gemini wait for the news to be delivered.</summary>
    private const int ShortNews = 5;

    private const string Permission = "PermissionRequest";
    private const string Hooks = "hooks";

    /// <summary>Gemini groups its hooks by the name of who added them.</summary>
    private const string OwnName = "dashy";

    private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <param name="json">The file, or null when there is none yet.</param>
    /// <param name="program">Full path of <see cref="HelperName"/>.</param>
    /// <exception cref="JsonException">The file is not in the expected shape, so it must not be touched.</exception>
    public static string Connect(string? json, AgentKind agent, string program)
    {
        var root = Open(json);
        if (HasOwnFile(agent))
        {
            return OwnFile(program).ToJsonString(Readable) + "\n";
        }

        Remove(root);
        if (agent == AgentKind.Gemini)
        {
            root[OwnName] = root[OwnName] is null ? GeminiEntries(program) : throw new JsonException("The name is taken.");
            return root.ToJsonString(Readable) + "\n";
        }

        var hooks = root[Hooks]?.AsObject() ?? [];
        root[Hooks] = hooks;
        foreach (var name in EventsOf(agent))
        {
            var groups = hooks[name]?.AsArray() ?? [];
            hooks[name] = groups;
            groups.Add((JsonNode)new JsonObject { [Hooks] = new JsonArray(EntryOf(agent, name, program)) });
        }

        return root.ToJsonString(Readable) + "\n";
    }

    /// <exception cref="JsonException">The file is not in the expected shape, so it must not be touched.</exception>
    public static string Disconnect(string json)
    {
        var root = Open(json);
        Remove(root);
        return root.ToJsonString(Readable) + "\n";
    }

    /// <summary>True when the agent calls this copy of Dashy on every event.</summary>
    public static bool IsConnected(string? json, AgentKind agent, string program)
    {
        try
        {
            var root = Open(json);
            if (HasOwnFile(agent))
            {
                return JsonNode.DeepEquals(root, OwnFile(program));
            }

            if (agent == AgentKind.Gemini)
            {
                return JsonNode.DeepEquals(root[OwnName], GeminiEntries(program));
            }

            var hooks = root[Hooks] as JsonObject;
            return hooks is not null && EventsOf(agent).All(name =>
                Entries(hooks[name]).Any(e => JsonNode.DeepEquals(e, EntryOf(agent, name, program))));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>True when any copy of Dashy left entries there.</summary>
    public static bool HasEntries(string? json)
    {
        try
        {
            var root = Open(json);
            return IsOurs(root[OwnName]) || (root[Hooks] is JsonObject hooks && hooks.Any(h => Entries(h.Value).Any(IsOurs)));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>True when the whole file belongs to Dashy.</summary>
    public static bool HasOwnFile(AgentKind agent) => agent == AgentKind.Copilot;

    /// <summary>
    /// Copilot would ask Dashy even about what the user already allowed, without telling it apart. So Dashy does not
    /// answer for it, and only hears when it asks on its own screen.
    /// </summary>
    private static JsonObject OwnFile(string program)
    {
        var hooks = new JsonObject();
        foreach (var name in (string[])["SessionStart", "UserPromptSubmit", "Notification", "Stop", "SessionEnd"])
        {
            var entry = new JsonObject { ["type"] = "command", ["exec"] = program, ["args"] = new JsonArray("copilot"), ["timeoutSec"] = ShortNews };
            if (name == "Notification")
            {
                entry["matcher"] = "permission_prompt|elicitation_dialog";
            }

            hooks[name] = new JsonArray(entry);
        }

        return new JsonObject { ["version"] = 1, [Hooks] = hooks };
    }

    /// <summary>
    /// Gemini does not tell when it asks the user, and asking Dashy about every tool would mean guessing. So Dashy only
    /// hears when it works and when it stops.
    /// </summary>
    private static JsonObject GeminiEntries(string program)
    {
        var events = new JsonObject();
        foreach (var name in (string[])["SessionStart", "PreInvocation", "Stop"])
        {
            events[name] = new JsonArray(new JsonObject { ["type"] = "command", ["command"] = InShell(program, "gemini"), ["timeout"] = ShortNews });
        }

        return events;
    }

    private static string InShell(string program, string agent) => $"{(program.Contains(' ', StringComparison.Ordinal) ? $"\"{program}\"" : program)} {agent}";

    private static string[] EventsOf(AgentKind agent) => agent == AgentKind.Claude
        ? ["SessionStart", "UserPromptSubmit", Permission, "Stop", "StopFailure", "Interrupt", "SessionEnd"]
        : ["SessionStart", "UserPromptSubmit", Permission, "Stop", "Interrupt", "SessionEnd"];

    private static JsonObject EntryOf(AgentKind agent, string name, string program)
    {
        var entry = new JsonObject { ["type"] = "command" };
        if (agent == AgentKind.Claude)
        {
            // Started without a shell, so nothing in the path needs quoting.
            entry["command"] = program;
            entry["args"] = new JsonArray("claude");
        }
        else
        {
            entry["command"] = InShell(program, "codex");
        }

        if (name == Permission)
        {
            entry["timeout"] = LongestAnswer;
        }
        else if (name is not ("SessionEnd" or "Interrupt"))
        {
            // Only news, so the agent does not wait for it.
            entry["async"] = true;
        }

        return entry;
    }

    private static JsonObject Open(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            var root = JsonNode.Parse(json, documentOptions: new() { AllowDuplicateProperties = false }) as JsonObject ?? throw new JsonException("Not an object.");
            if (root[Hooks] is { } hooks && (hooks is not JsonObject all || all.Any(h => h.Value is not JsonArray)))
            {
                throw new JsonException("Unknown shape of hooks.");
            }

            return root;
        }
        catch (InvalidOperationException e)
        {
            throw new JsonException("Unknown shape.", e);
        }
    }

    private static IEnumerable<JsonObject> Entries(JsonNode? groups) =>
        (groups as JsonArray ?? []).OfType<JsonObject>().SelectMany(g => g[Hooks] is JsonArray inside ? inside.OfType<JsonObject>() : [g]);

    private static bool IsOurs(JsonObject entry) =>
        (entry["command"] ?? entry["exec"]) is JsonValue value && value.TryGetValue(out string? command) && command.Contains(HelperName, StringComparison.OrdinalIgnoreCase);

    private static bool IsOurs(JsonNode? own) => own is JsonObject events && events.Any(e => Entries(e.Value).Any(IsOurs));

    private static void Remove(JsonObject root)
    {
        if (IsOurs(root[OwnName]))
        {
            root.Remove(OwnName);
        }

        if (root[Hooks] is not JsonObject hooks)
        {
            return;
        }

        var hadOurs = false;
        foreach (var (name, value) in hooks.ToList())
        {
            var hadHere = false;
            var groups = value!.AsArray();
            foreach (var group in groups.OfType<JsonObject>().ToList())
            {
                if (group[Hooks] is not JsonArray entries || entries.OfType<JsonObject>().Where(IsOurs).ToList() is not { Count: > 0 } ours)
                {
                    continue;
                }

                hadHere = true;
                ours.ForEach(e => entries.Remove(e));
                if (entries.Count == 0)
                {
                    groups.Remove(group);
                }
            }

            hadOurs |= hadHere;
            if (hadHere && groups.Count == 0)
            {
                hooks.Remove(name);
            }
        }

        if (hadOurs && hooks.Count == 0)
        {
            root.Remove(Hooks);
        }
    }
}
