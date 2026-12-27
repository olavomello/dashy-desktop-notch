using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Dashy.Core.Agents;

public enum AgentRequestKind
{
    Command,
    Edit,

    /// <summary>It needs an answer in words, which only the agent's own screen can take.</summary>
    Question,
    Other,
}

/// <summary>What an agent wants to do, in full, so the user can judge it.</summary>
/// <param name="Tool">Name the agent gives to the action.</param>
/// <param name="Detail">The exact command, change or arguments. Characters that could disguise it are written out.</param>
/// <param name="CanDecide">False when it cannot be judged here, so only the agent's own screen may answer.</param>
public sealed record AgentRequest(AgentRequestKind Kind, string Tool, string Detail, bool CanDecide)
{
    /// <summary>Longer than this, nobody would read it in the notch.</summary>
    public const int MaxDetail = 20_000;

    private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    internal static AgentRequest Read(JsonElement root)
    {
        var tool = Reveal(AgentEvent.Text(root, "tool_name") ?? "");
        var input = root.TryGetProperty("tool_input", out var value) ? value : default;
        var (kind, detail) = Describe(tool, input);
        var isComplete = tool.Length > 0 && detail.Length is > 0 and <= MaxDetail;
        return new(kind, tool, detail.Length > MaxDetail ? detail[..MaxDetail] : detail, isComplete && kind != AgentRequestKind.Question);
    }

    /// <summary>Writes out characters that are invisible or change the direction of the text, which could hide part of a command.</summary>
    public static string Reveal(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var rune in text.Replace("\r\n", "\n", StringComparison.Ordinal).EnumerateRunes())
        {
            var isHidden = rune.Value is not ('\n' or '\t')
                && Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator
                    or UnicodeCategory.ParagraphSeparator or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned;
            result.Append(isHidden ? $"<U+{rune.Value:X4}>" : rune.ToString());
        }

        return result.ToString();
    }

    private static (AgentRequestKind Kind, string Detail) Describe(string tool, JsonElement input) => tool switch
    {
        "AskUserQuestion" or "ExitPlanMode" => (AgentRequestKind.Question, QuestionOf(input)),
        "Bash" or "PowerShell" when AgentEvent.Text(input, "command") is { } command && HasOnly(input, "command", "description", "timeout") =>
            (AgentRequestKind.Command, Reveal(command)),
        "apply_patch" when AgentEvent.Text(input, "command") is { } patch => (AgentRequestKind.Edit, Reveal(patch)),
        "Edit" or "Write" or "MultiEdit" or "NotebookEdit" => (AgentRequestKind.Edit, Everything(input)),
        // The name says who acts and may be too long for the title.
        _ => (AgentRequestKind.Other, $"{tool}\n{Everything(input)}".Trim()),
    };

    /// <summary>An argument that is not shown could change what the command does, so then everything is shown.</summary>
    private static bool HasOnly(JsonElement input, params string[] names) => input.EnumerateObject().All(p => names.Contains(p.Name));

    private static string QuestionOf(JsonElement input)
    {
        if (input.ValueKind == JsonValueKind.Object && input.TryGetProperty("questions", out var questions) && questions.ValueKind == JsonValueKind.Array)
        {
            return Reveal(string.Join('\n', questions.EnumerateArray().Select(q => AgentEvent.Text(q, "question")).OfType<string>()));
        }

        return Reveal(AgentEvent.Text(input, "plan") ?? "");
    }

    /// <summary>Each argument by name, with texts as they are.</summary>
    private static string Everything(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object)
        {
            return input.ValueKind == JsonValueKind.Undefined ? "" : Reveal(input.GetRawText());
        }

        return string.Join('\n', input.EnumerateObject().Select(p =>
            $"{Reveal(p.Name)}: {Reveal(p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString()! : JsonSerializer.Serialize(p.Value, Readable))}"));
    }
}
