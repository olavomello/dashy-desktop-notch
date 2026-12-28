using System.Text.Json;
using System.Text.Json.Nodes;
using Dashy.Core.Agents;

namespace Dashy.Core.Tests.Agents;

public class AgentHooksTests
{
    private const string Program = @"C:\Apps\Dashy\Dashy.Hook.exe";

    private const string Existing = """
        {
          "theme": "dark — é",
          "hooks": {
            "Stop": [ { "matcher": "x", "hooks": [ { "type": "command", "command": "mine.exe Dashy" } ] } ],
            "Empty": []
          },
          "last": 1
        }
        """;

    public static TheoryData<AgentKind> Agents => [.. Enum.GetValues<AgentKind>().Where(a => !AgentHooks.HasOwnFile(a))];

    [Theory]
    [MemberData(nameof(Agents))]
    public void Connects_and_leaves_the_file_as_it_was_after_disconnecting(AgentKind agent)
    {
        Assert.False(AgentHooks.IsConnected(Existing, agent, Program));

        var connected = AgentHooks.Connect(Existing, agent, Program);

        Assert.True(AgentHooks.IsConnected(connected, agent, Program));
        Assert.Contains("dark — é", connected, StringComparison.Ordinal);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(Existing), JsonNode.Parse(AgentHooks.Disconnect(connected))));
    }

    [Theory]
    [MemberData(nameof(Agents))]
    public void Starts_a_file_and_leaves_it_empty(AgentKind agent)
    {
        var connected = AgentHooks.Connect(null, agent, Program);

        Assert.True(AgentHooks.IsConnected(connected, agent, Program));
        Assert.Equal("{}", AgentHooks.Disconnect(connected).Trim());
    }

    [Fact]
    public void Copilot_has_a_file_of_its_own()
    {
        const string Program = @"C:\My Apps\Dashy.Hook.exe";
        var file = AgentHooks.Connect(null, AgentKind.Copilot, Program);

        Assert.True(AgentHooks.IsConnected(file, AgentKind.Copilot, Program));
        Assert.False(AgentHooks.IsConnected(file, AgentKind.Copilot, @"D:\old\Dashy.Hook.exe"));
        Assert.True(AgentHooks.HasEntries(file));
        Assert.DoesNotContain("PermissionRequest", file, StringComparison.OrdinalIgnoreCase);
        Assert.False(AgentHooks.HasEntries("""{"version":1,"hooks":{"Stop":[{"type":"command","exec":"mine.exe"}]}}"""));
    }

    [Fact]
    public void Gemini_keeps_its_hooks_by_name()
    {
        const string Mine = """{"lint":{"enabled":false,"PostToolUse":[{"matcher":"*","hooks":[{"command":"lint"}]}]}}""";
        var file = JsonNode.Parse(AgentHooks.Connect(Mine, AgentKind.Gemini, Program))!;

        Assert.Equal(["SessionStart", "PreInvocation", "Stop"], file["dashy"]!.AsObject().Select(e => e.Key));
        Assert.Equal(Program + " gemini", (string?)file["dashy"]!["Stop"]![0]!["command"]);
        Assert.NotNull(file["lint"]);
        Assert.False(AgentHooks.IsConnected(file.ToJsonString(), AgentKind.Gemini, @"D:\old\Dashy.Hook.exe"));
        Assert.True(AgentHooks.HasEntries(AgentHooks.Connect(null, AgentKind.Gemini, @"D:\old\Dashy.Hook.exe")));

        // Somebody else took the name.
        Assert.Throws<JsonException>(() => AgentHooks.Connect("""{"dashy":{"Stop":[{"command":"mine"}]}}""", AgentKind.Gemini, Program));
    }

    [Fact]
    public void Connecting_again_replaces_an_old_copy()
    {
        var old = AgentHooks.Connect(null, AgentKind.Claude, @"D:\old\Dashy.Hook.exe");
        Assert.False(AgentHooks.IsConnected(old, AgentKind.Claude, Program));
        Assert.True(AgentHooks.HasEntries(old));

        var connected = AgentHooks.Connect(old, AgentKind.Claude, Program);

        Assert.DoesNotContain("old", connected, StringComparison.Ordinal);
        Assert.Equal(connected, AgentHooks.Connect(connected, AgentKind.Claude, Program));
    }

    [Fact]
    public void Quotes_a_path_with_spaces_for_the_shell() =>
        Assert.Contains(@"\""C:\\My Apps\\Dashy.Hook.exe\"" codex", AgentHooks.Connect(null, AgentKind.Codex, @"C:\My Apps\Dashy.Hook.exe"), StringComparison.Ordinal);

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"hooks":[]}""")]
    [InlineData("""{"hooks":{"Stop":{}}}""")]
    [InlineData("""{"a":1,"a":2}""")]
    [InlineData("{ \"a\": 1 // comment\n}")]
    public void Never_touches_a_file_it_does_not_understand(string json)
    {
        Assert.ThrowsAny<JsonException>(() => AgentHooks.Connect(json, AgentKind.Claude, Program));
        Assert.False(AgentHooks.IsConnected(json, AgentKind.Claude, Program));
        Assert.False(AgentHooks.HasEntries(json));
    }
}
