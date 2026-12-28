using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Dashy.Core.Agents;

public enum AgentLimitKind
{
    /// <summary>The short window, of some hours.</summary>
    Session,
    Week,
    Month,
    Chat,
    PremiumRequests,
}

/// <summary>How much of one limit of the plan is used.</summary>
/// <param name="Scope">What it counts, when it is not everything. Null otherwise.</param>
/// <param name="Used">From 0 to 100.</param>
/// <param name="ResetsAt">Null when the agent does not tell.</param>
public sealed partial record AgentLimit(AgentLimitKind Kind, string? Scope, double Used, DateTimeOffset? ResetsAt)
{
    private const string Everything = "all models";
    private const int MostLimits = 8;
    private const int LongestScope = 40;

    /// <summary>With the year first tried as given, and then as the one that makes it closest to now.</summary>
    private static readonly string[] Dates = ["MMM d, yyyy, h:mmtt", "MMM d, yyyy, htt", "MMM d, h:mmtt", "MMM d, htt", "h:mmtt", "htt"];

    /// <summary>Reads what the usage command of Claude Code answers. Empty when it tells of no limit.</summary>
    /// <exception cref="JsonException">It is not an answer of that command.</exception>
    public static IReadOnlyList<AgentLimit> ReadClaude(string json, DateTimeOffset now)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (Number(root, "num_turns") != 0 || AgentEvent.Text(root, "result") is not { } text)
        {
            throw new JsonException("Not the usage command.");
        }

        return [.. ClaudeLine().Matches(text).Take(MostLimits).Select(m => new AgentLimit(
            m.Groups["window"].Value == "session" ? AgentLimitKind.Session : AgentLimitKind.Week,
            m.Groups["scope"].Value is { Length: > 0 and <= LongestScope } scope && scope != Everything ? AgentRequest.Reveal(scope) : null,
            Percent(double.Parse(m.Groups["used"].Value, CultureInfo.InvariantCulture)),
            m.Groups["reset"].Success ? ReadTime(m.Groups["reset"].Value, m.Groups["zone"].Value, now) : null))];
    }

    /// <summary>Reads the answer of Codex to <c>account/rateLimits/read</c>.</summary>
    public static IReadOnlyList<AgentLimit> ReadCodex(JsonElement result)
    {
        var limits = new List<AgentLimit>();
        foreach (var name in (string[])["primary", "secondary"])
        {
            if (Child(Child(result, "rateLimits"), name) is { ValueKind: JsonValueKind.Object } window && Number(window, "usedPercent") is { } used)
            {
                var kind = Number(window, "windowDurationMins") switch
                {
                    <= 24 * 60 => AgentLimitKind.Session,
                    > 8 * 24 * 60 => AgentLimitKind.Month,
                    null => name == "primary" ? AgentLimitKind.Session : AgentLimitKind.Week,
                    _ => AgentLimitKind.Week,
                };
                limits.Add(new(kind, null, Percent(used), Number(window, "resetsAt") is { } at and > 0 and < 1e11 ? DateTimeOffset.FromUnixTimeSeconds((long)at) : null));
            }
        }

        return limits;
    }

    /// <summary>
    /// Reads the answer of Copilot to <c>account.getQuota</c>. The date it gives for the reset is the time of the
    /// question, so it is left out.
    /// </summary>
    public static IReadOnlyList<AgentLimit> ReadCopilot(JsonElement result)
    {
        var quotas = Child(result, "quotaSnapshots");
        var limits = new List<AgentLimit>();
        foreach (var (name, kind) in ((string, AgentLimitKind)[])[("chat", AgentLimitKind.Chat), ("premium_interactions", AgentLimitKind.PremiumRequests)])
        {
            if (Child(quotas, name) is { ValueKind: JsonValueKind.Object } quota
                && Number(quota, "entitlementRequests") > 0
                && Child(quota, "isUnlimitedEntitlement") is not { ValueKind: JsonValueKind.True }
                && Number(quota, "remainingPercentage") is { } left)
            {
                limits.Add(new(kind, null, Percent(100 - left), null));
            }
        }

        return limits;
    }

    private static double Percent(double value) => Math.Clamp(value, 0, 100);

    private static JsonElement? Child(JsonElement? parent, string name) =>
        parent is { ValueKind: JsonValueKind.Object } all && all.TryGetProperty(name, out var value) ? value : null;

    private static double? Number(JsonElement? parent, string name) =>
        Child(parent, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetDouble(out var number) ? number : null;

    private static DateTimeOffset? ReadTime(string text, string zoneName, DateTimeOffset now)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(zoneName, out var zone))
        {
            return null;
        }

        var today = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        foreach (var format in Dates)
        {
            // Without a year, it reads February 29 only in a leap one, so the current year goes along.
            var hasYear = format.Contains('y', StringComparison.Ordinal);
            var hasDay = format.Contains('d', StringComparison.Ordinal);
            var (full, whole) = hasYear ? (text, format)
                : hasDay ? ($"{today:yyyy} {text}", $"yyyy {format}")
                : ($"{today:yyyy-MM-dd} {text}", $"yyyy-MM-dd {format}");
            if (!DateTime.TryParseExact(full, whole, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            {
                continue;
            }

            // A reset is ahead, so one that seems long gone is next year, or tomorrow.
            time = hasYear ? time
                : hasDay ? time < today.AddMonths(-6) ? time.AddYears(1) : time
                : time < today ? time.AddDays(1) : time;
            return zone.IsInvalidTime(time) ? null : new DateTimeOffset(time, zone.GetUtcOffset(time));
        }

        return null;
    }

    [GeneratedRegex(@"^Current (?<window>session|week)(?: \((?<scope>[^)\r\n]+)\))?: (?<used>\d{1,3}(?:\.\d+)?)% used(?: · resets (?<reset>[^(\r\n]+) \((?<zone>[^)\r\n]+)\))?", RegexOptions.Multiline, 1000)]
    private static partial Regex ClaudeLine();
}
