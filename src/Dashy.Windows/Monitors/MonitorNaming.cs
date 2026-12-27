namespace Dashy.Windows.Monitors;

internal static class MonitorNaming
{
    /// <summary>
    /// Picks one name for each monitor. A monitor without a name becomes "Display 1", and equal names get their
    /// position so the user can tell them apart.
    /// </summary>
    public static IReadOnlyList<string> MakeDistinct(IReadOnlyList<string?> names)
    {
        var filled = names.Select((name, index) =>
            string.IsNullOrWhiteSpace(name) ? $"Display {index + 1}" : name.Trim()).ToList();
        return [.. filled.Select((name, index) =>
            filled.Count(other => other == name) > 1 ? $"{name} ({index + 1})" : name)];
    }
}
