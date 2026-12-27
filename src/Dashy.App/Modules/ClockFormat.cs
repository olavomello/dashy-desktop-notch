using System.Globalization;

namespace Dashy.App.Modules;

internal static class ClockFormat
{
    /// <summary>Minutes and seconds, with hours only when needed.</summary>
    public static string Format(TimeSpan time) =>
        time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss", CultureInfo.InvariantCulture);
}
