using Dashy.Core.Focus;

namespace Dashy.App.Modules;

internal static class FocusText
{
    public static string NameOf(FocusKind kind) => kind switch
    {
        FocusKind.Focus => Strings.FocusPeriod,
        FocusKind.ShortBreak => Strings.ShortBreak,
        FocusKind.LongBreak => Strings.LongBreak,
        _ => Strings.CustomTimer,
    };

    /// <summary>Counts whole seconds up, so it shows 0:00 only when the time is over.</summary>
    public static string Remaining(TimeSpan time) => ClockFormat.Format(TimeSpan.FromSeconds(Math.Ceiling(time.TotalSeconds)));
}
