using System.Text.Json;
using Dashy.Core.Agents;

namespace Dashy.Core.Tests.Agents;

public sealed class AgentLimitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 18, 0, 0, TimeSpan.FromHours(-5));

    [Fact]
    public void Reads_the_usage_command_of_claude()
    {
        var limits = AgentLimit.ReadClaude(
            Claude("You are using your subscription\n\nCurrent session: 63% used · resets Dec 27, 7:40pm (America/Toronto)\nCurrent week (all models): 19.5% used · resets Jan 2, 2027, 5pm (America/Toronto)\nCurrent week (Opus): 4% used\n\n  94% of your usage was long"),
            Now);

        Assert.Equal(
            [
                new(AgentLimitKind.Session, null, 63, new(2026, 12, 27, 19, 40, 0, TimeSpan.FromHours(-5))),
                new(AgentLimitKind.Week, null, 19.5, new(2027, 1, 2, 17, 0, 0, TimeSpan.FromHours(-5))),
                new(AgentLimitKind.Week, "Opus", 4, null),
            ],
            limits);
    }

    [Theory]
    [InlineData("Jan 2, 5pm", "2027-01-02T17:00:00-05:00")]
    [InlineData("Dec 27, 5:59pm", "2026-12-27T17:59:00-05:00")]
    [InlineData("7:40pm", "2026-12-27T19:40:00-05:00")]
    [InlineData("1am", "2026-12-28T01:00:00-05:00")]
    [InlineData("soon", null)]
    public void Finds_the_day_of_a_reset(string text, string? expected) => Assert.Equal(
        expected is null ? null : DateTimeOffset.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
        Assert.Single(AgentLimit.ReadClaude(Claude($"Current session: 1% used · resets {text} (America/Toronto)"), Now)).ResetsAt);

    [Fact]
    public void Reset_in_an_unknown_zone_is_left_out() =>
        Assert.Null(Assert.Single(AgentLimit.ReadClaude(Claude("Current session: 1% used · resets 5pm (Nowhere/Here)"), Now)).ResetsAt);

    [Theory]
    [InlineData("""{"num_turns":1,"result":"Current session: 1% used"}""")]
    [InlineData("""{"num_turns":0}""")]
    [InlineData("[]")]
    [InlineData("")]
    public void Refuses_what_is_not_the_usage_command(string json) => Assert.ThrowsAny<JsonException>(() => AgentLimit.ReadClaude(json, Now));

    [Fact]
    public void No_plan_has_no_limits() => Assert.Empty(AgentLimit.ReadClaude(Claude("Total cost: $0.00"), Now));

    [Fact]
    public void Reads_the_windows_of_codex()
    {
        var limits = AgentLimit.ReadCodex(Json("""{"rateLimits":{"primary":{"usedPercent":12,"windowDurationMins":300,"resetsAt":1798435195},"secondary":{"usedPercent":130,"windowDurationMins":10080,"resetsAt":null}}}"""));

        Assert.Equal(
            [
                new(AgentLimitKind.Session, null, 12, DateTimeOffset.FromUnixTimeSeconds(1798435195)),
                new(AgentLimitKind.Week, null, 100, null),
            ],
            limits);
    }

    [Fact]
    public void Names_the_windows_of_codex_by_their_length()
    {
        var limits = AgentLimit.ReadCodex(Json("""{"rateLimits":{"primary":{"usedPercent":1,"windowDurationMins":43200},"secondary":{"usedPercent":2,"windowDurationMins":null}}}"""));

        Assert.Equal([AgentLimitKind.Month, AgentLimitKind.Week], limits.Select(l => l.Kind));
    }

    [Fact]
    public void Reads_the_quotas_of_copilot_that_have_a_limit()
    {
        var limits = AgentLimit.ReadCopilot(Json("""{"quotaSnapshots":{"chat":{"entitlementRequests":200,"remainingPercentage":89,"isUnlimitedEntitlement":false,"resetDate":"2026-12-28T00:21:28Z"},"premium_interactions":{"entitlementRequests":0,"remainingPercentage":0},"completions":{"entitlementRequests":2000,"remainingPercentage":50}}}"""));

        Assert.Equal([new(AgentLimitKind.Chat, null, 11, null)], limits);
        Assert.Empty(AgentLimit.ReadCopilot(Json("""{"quotaSnapshots":{"chat":{"entitlementRequests":5,"remainingPercentage":100,"isUnlimitedEntitlement":true}}}""")));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"rateLimits":{"primary":null},"quotaSnapshots":{"chat":7}}""")]
    public void Unknown_answers_have_no_limits(string json)
    {
        Assert.Empty(AgentLimit.ReadCodex(Json(json)));
        Assert.Empty(AgentLimit.ReadCopilot(Json(json)));
    }

    private static string Claude(string text) => JsonSerializer.Serialize(new { num_turns = 0, result = text });

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;
}
