namespace Dashy.Core.Prompter;

/// <summary>What the teleprompter keeps between uses.</summary>
public sealed record PrompterData
{
    public string Text { get; init; } = "";

    public PrompterData Sanitize() => this with { Text = Script.Limit(Text ?? "") };
}
