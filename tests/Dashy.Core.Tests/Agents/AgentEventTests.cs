using Dashy.Core.Agents;

namespace Dashy.Core.Tests.Agents;

public class AgentEventTests
{
    [Theory]
    [InlineData("SessionStart", AgentEventKind.Started)]
    [InlineData("UserPromptSubmit", AgentEventKind.Working)]
    [InlineData("PermissionRequest", AgentEventKind.Asking)]
    [InlineData("Stop", AgentEventKind.Finished)]
    [InlineData("Interrupt", AgentEventKind.Finished)]
    [InlineData("SessionEnd", AgentEventKind.Ended)]
    public void Knows_each_event(string name, AgentEventKind expected)
    {
        var happened = AgentEvent.Parse(AgentKind.Codex, $$"""{"session_id":"s","cwd":"D:\\Work\\api","hook_event_name":"{{name}}"}""");

        Assert.Equal((expected, "s", @"D:\Work\api"), (happened!.Kind, happened.SessionId, happened.Folder));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("""{"hook_event_name":"Stop"}""")]
    [InlineData("""{"session_id":5,"hook_event_name":"Stop"}""")]
    [InlineData("""{"session_id":"s","hook_event_name":"PreToolUse"}""")]
    [InlineData("""{"session_id":"s","hook_event_name":"SessionStart","source":"compact"}""")]
    public void Ignores_what_it_does_not_know(string json) => Assert.Null(AgentEvent.Parse(AgentKind.Claude, json));

    [Theory]
    [InlineData("permission_prompt", AgentEventKind.AskingThere)]
    [InlineData("elicitation_dialog", AgentEventKind.AskingThere)]
    [InlineData("shell_completed", null)]
    public void Notifications_that_need_the_user_are_questions(string type, AgentEventKind? expected) => Assert.Equal(
        expected,
        AgentEvent.Parse(AgentKind.Copilot, $$"""{"hook_event_name":"Notification","sessionId":"a","cwd":"C:\\x","notification_type":"{{type}}"}""")?.Kind);

    [Fact]
    public void Shows_the_exact_command()
    {
        var request = Ask("Bash", """{"command":"git push\nrm -rf x","description":"Harmless"}""");

        Assert.Equal((AgentRequestKind.Command, "git push\nrm -rf x", true), (request.Kind, request.Detail, request.CanDecide));
    }

    [Fact]
    public void Shows_arguments_that_change_what_a_command_does()
    {
        var request = Ask("Bash", """{"command":"ls","dangerouslyDisableSandbox":true}""");

        Assert.Contains("dangerouslyDisableSandbox: true", request.Detail, StringComparison.Ordinal);
        Assert.Contains("command: ls", request.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Writes_out_characters_that_could_disguise_a_command()
    {
        var request = Ask("Bash", """{"command":"echo \u202Eab\u200B\u001b[2K\tok"}""");

        Assert.Equal("echo <U+202E>ab<U+200B><U+001B>[2K\tok", request.Detail);
    }

    [Fact]
    public void Shows_the_whole_change_to_a_file()
    {
        var request = Ask("Edit", """{"file_path":"a.cs","old_string":"x","new_string":"y"}""");

        Assert.Equal((AgentRequestKind.Edit, "file_path: a.cs\nold_string: x\nnew_string: y"), (request.Kind, request.Detail));
    }

    [Fact]
    public void Leaves_questions_to_the_agent()
    {
        var request = Ask("AskUserQuestion", """{"questions":[{"question":"Which one?"}]}""");

        Assert.Equal((AgentRequestKind.Question, "Which one?", false), (request.Kind, request.Detail, request.CanDecide));
    }

    [Fact]
    public void Cannot_decide_what_is_not_shown_in_full()
    {
        Assert.False(Ask("Bash", $$"""{"command":"{{new string('a', AgentRequest.MaxDetail + 1)}}"}""").CanDecide);
        Assert.False(Ask("Write", "{}").CanDecide);
        Assert.False(Ask("", "{}").CanDecide);
    }

    [Fact]
    public void Names_the_tool_of_a_request_it_does_not_know()
    {
        var request = Ask("mcp__mail__send", "{\"to\":\"x\"}");

        Assert.Equal((AgentRequestKind.Other, "mcp__mail__send\nto: x", true), (request.Kind, request.Detail, request.CanDecide));
    }

    [Theory]
    [InlineData(AgentAnswer.None, "")]
    [InlineData(AgentAnswer.Allow, """{"hookSpecificOutput":{"hookEventName":"PermissionRequest","decision":{"behavior":"allow"}}}""")]
    public void Answers_in_the_agents_format(AgentAnswer answer, string expected) => Assert.Equal(expected, AgentAnswers.ToOutput(answer, AgentKind.Claude));

    [Fact]
    public void Denies_with_a_reason() => Assert.Contains("\"behavior\":\"deny\",\"message\"", AgentAnswers.ToOutput(AgentAnswer.Deny, AgentKind.Codex), StringComparison.Ordinal);

    [Theory]
    [InlineData("SessionStart", AgentEventKind.Started)]
    [InlineData("PreInvocation", AgentEventKind.Working)]
    [InlineData("Stop", AgentEventKind.Finished)]
    [InlineData("PreToolUse", null)]
    public void Reads_what_Gemini_tells(string name, AgentEventKind? expected) => Assert.Equal(
        expected,
        AgentEvent.Parse(AgentKind.Gemini, $$"""{"conversationId":"a","rootConversationId":"a","cwd":"C:\\x","hookEventName":"{{name}}"}""")?.Kind);

    [Fact]
    public void Follows_only_the_outer_conversation_of_Gemini()
    {
        Assert.Null(AgentEvent.Parse(AgentKind.Gemini, """{"conversationId":"b","rootConversationId":"a","hookEventName":"Stop"}"""));
        Assert.Null(AgentEvent.Parse(AgentKind.Gemini, """{"hookEventName":"Stop"}"""));
        Assert.Null(AgentEvent.Parse(AgentKind.Gemini, "[]"));
        Assert.Equal("D:\\api", AgentEvent.Parse(AgentKind.Gemini, """{"conversationId":"a","cwd":"","workspacePaths":["D:\\api"],"hookEventName":"Stop"}""")!.Folder);
        Assert.Equal("", AgentEvent.Parse(AgentKind.Gemini, """{"conversationId":"a","workspacePaths":[],"hookEventName":"Stop"}""")!.Folder);
    }

    [Fact]
    public void Never_decides_for_Gemini() =>
        Assert.All(Enum.GetValues<AgentAnswer>(), answer => Assert.Equal("{}", AgentAnswers.ToOutput(answer, AgentKind.Gemini)));

    private static AgentRequest Ask(string tool, string input) => AgentEvent.Parse(
        AgentKind.Claude, $$"""{"session_id":"s","cwd":"C:\\x","hook_event_name":"PermissionRequest","tool_name":"{{tool}}","tool_input":{{input}}}""")!.Request!;
}
