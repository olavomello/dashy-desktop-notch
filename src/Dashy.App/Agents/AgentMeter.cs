using System.Globalization;
using System.Windows;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>The plan of one agent, told by its fullest limit. The others are in the tip.</summary>
internal sealed class AgentMeter
{
    public AgentMeter(AgentKind agent, IReadOnlyList<AgentLimit> limits, DateTimeOffset now)
    {
        var fullest = limits.MaxBy(l => l.Used)!;
        Agent = AgentText.NameOf(agent);
        Percent = AgentText.PercentOf(fullest);
        Caption = Describe(fullest, now);
        Filled = new GridLength(fullest.Used, GridUnitType.Star);
        Free = new GridLength(100 - fullest.Used, GridUnitType.Star);
        Tip = string.Join('\n', limits.Select(l => string.Format(CultureInfo.InvariantCulture, Strings.AgentLimitLine, Describe(l, now), AgentText.PercentOf(l))).Prepend(Agent));
    }

    public string Agent { get; }

    public string Percent { get; }

    public string Caption { get; }

    public GridLength Filled { get; }

    public GridLength Free { get; }

    public string Tip { get; }

    private static string Describe(AgentLimit limit, DateTimeOffset now) => AgentText.ResetOf(limit, now) is { } reset
        ? string.Format(CultureInfo.InvariantCulture, Strings.AgentLimitUntil, AgentText.NameOf(limit), reset)
        : AgentText.NameOf(limit);
}
