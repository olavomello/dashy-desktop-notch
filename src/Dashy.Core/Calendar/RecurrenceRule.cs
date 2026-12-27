using System.Globalization;

namespace Dashy.Core.Calendar;

internal enum Frequency
{
    Daily,
    Weekly,
    Monthly,
    Yearly,
}

/// <summary>A weekday, optionally only its nth one in the period. Negative counts from the end, zero means all.</summary>
internal readonly record struct RuleDay(int Ordinal, DayOfWeek Day);

/// <summary>The repetition rules calendar apps create (RFC 5545), in local time.</summary>
internal sealed record RecurrenceRule
{
    /// <summary>Enough for a daily event for more than a century. It stops rules that would never end.</summary>
    private const int MaxPeriods = 50_000;

    public Frequency Frequency { get; private init; }

    public int Interval { get; private init; } = 1;

    public int? Count { get; private init; }

    /// <summary>Last moment allowed, inclusive.</summary>
    public IcsTime? Until { get; private init; }

    private IReadOnlyList<RuleDay> Days { get; init; } = [];

    private IReadOnlyList<int> MonthDays { get; init; } = [];

    private IReadOnlyList<int> Months { get; init; } = [];

    private IReadOnlyList<int> Positions { get; init; } = [];

    private DayOfWeek WeekStart { get; init; } = DayOfWeek.Monday;

    /// <exception cref="FormatException">The rule is invalid or uses a part that is not supported.</exception>
    public static RecurrenceRule Parse(string value)
    {
        var rule = new RecurrenceRule();
        var hasFrequency = false;
        foreach (var part in value.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = part.IndexOf('=');
            var name = separator > 0 ? part[..separator].ToUpperInvariant() : "";
            var text = part[(separator + 1)..];
            hasFrequency |= name == "FREQ";
            rule = name switch
            {
                "FREQ" => rule with { Frequency = ParseFrequency(text) },
                "INTERVAL" => rule with { Interval = ParseNumber(text, 1, 10_000) },
                "COUNT" => rule with { Count = ParseNumber(text, 1, int.MaxValue) },
                "UNTIL" => rule with { Until = IcsTime.Parse(text, null) },
                "BYDAY" => rule with { Days = [.. text.Split(',').Select(ParseRuleDay)] },
                "BYMONTHDAY" => rule with { MonthDays = ParseNumbers(text, 31) },
                "BYMONTH" => rule with { Months = ParseNumbers(text, 12) },
                "BYSETPOS" => rule with { Positions = ParseNumbers(text, 366) },
                "WKST" => rule with { WeekStart = ParseDay(text) },
                _ => throw new FormatException("Unsupported recurrence rule."),
            };
        }

        return hasFrequency ? rule : throw new FormatException("The rule has no frequency.");
    }

    /// <summary>Occurrences in order, starting with <paramref name="start"/> itself. Limits are applied by the caller.</summary>
    public IEnumerable<DateTime> Expand(DateTime start, DateTime last, CancellationToken cancel)
    {
        yield return start;
        for (var period = 0; period < MaxPeriods; period++)
        {
            cancel.ThrowIfCancellationRequested();
            if (PeriodStart(start.Date, period) is not { } first || first > last)
            {
                yield break;
            }

            foreach (var day in PickPositions(DaysIn(first, start.Date)))
            {
                var occurrence = day + start.TimeOfDay;
                if (occurrence > start)
                {
                    yield return occurrence;
                }
            }
        }
    }

    private static Frequency ParseFrequency(string text) => text.ToUpperInvariant() switch
    {
        "DAILY" => Frequency.Daily,
        "WEEKLY" => Frequency.Weekly,
        "MONTHLY" => Frequency.Monthly,
        "YEARLY" => Frequency.Yearly,
        _ => throw new FormatException("Unsupported frequency."),
    };

    private static int ParseNumber(string text, int least, int most) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
        && number >= least && number <= most
            ? number
            : throw new FormatException("Number out of range.");

    private static int[] ParseNumbers(string text, int most) =>
        [.. text.Split(',').Select(t => ParseNumber(t, -most, most) is var n and not 0 ? n : throw new FormatException("Zero is not a position."))];

    private static RuleDay ParseRuleDay(string text) =>
        text.Length < 2 ? throw new FormatException("Unknown weekday.")
        : new(text.Length == 2 ? 0 : ParseNumber(text[..^2], -53, 53), ParseDay(text[^2..]));

    private static DayOfWeek ParseDay(string text) => text.ToUpperInvariant() switch
    {
        "SU" => DayOfWeek.Sunday,
        "MO" => DayOfWeek.Monday,
        "TU" => DayOfWeek.Tuesday,
        "WE" => DayOfWeek.Wednesday,
        "TH" => DayOfWeek.Thursday,
        "FR" => DayOfWeek.Friday,
        "SA" => DayOfWeek.Saturday,
        _ => throw new FormatException("Unknown weekday."),
    };

    /// <summary>First day of the nth period. Null past the end of the calendar.</summary>
    private DateTime? PeriodStart(DateTime start, int period)
    {
        var steps = (long)period * Interval;
        var months = Frequency == Frequency.Yearly ? steps * 12 : steps;
        var days = Frequency == Frequency.Weekly ? steps * 7 : steps;
        if ((Frequency is Frequency.Daily or Frequency.Weekly ? days / 365 : months / 12) > 8000 - (start.Year - 1800))
        {
            return null;
        }

        return Frequency switch
        {
            Frequency.Daily => start.AddDays(days),
            Frequency.Weekly => start.AddDays(days - (((int)start.DayOfWeek - (int)WeekStart + 7) % 7)),
            Frequency.Monthly => new DateTime(start.Year, start.Month, 1).AddMonths((int)months),
            _ => new DateTime(start.Year, 1, 1).AddMonths((int)months),
        };
    }

    private IEnumerable<DateTime> DaysIn(DateTime first, DateTime start) => Frequency switch
    {
        Frequency.Daily => IsAllowed(first) ? [first] : [],
        Frequency.Weekly => Enumerable.Range(0, 7).Select(i => first.AddDays(i))
            .Where(d => HasMonth(d) && (Days.Count == 0 ? d.DayOfWeek == start.DayOfWeek : HasWeekday(d))),
        Frequency.Monthly => HasMonth(first) ? DaysInMonth(first, start) : [],
        _ => DaysInYear(first, start),
    };

    private IEnumerable<DateTime> DaysInYear(DateTime first, DateTime start)
    {
        if (Months.Count == 0 && MonthDays.Count == 0 && Days.Count > 0)
        {
            return MatchOrdinals(Enumerable.Range(0, DateTime.IsLeapYear(first.Year) ? 366 : 365).Select(i => first.AddDays(i)));
        }

        var months = Months.Count > 0 ? Months.Where(m => m > 0).Distinct().Order()
            : MonthDays.Count > 0 ? Enumerable.Range(1, 12)
            : [start.Month];
        return months.SelectMany(m => DaysInMonth(new DateTime(first.Year, m, 1), start));
    }

    private IEnumerable<DateTime> DaysInMonth(DateTime first, DateTime start)
    {
        var days = Enumerable.Range(0, DateTime.DaysInMonth(first.Year, first.Month)).Select(i => first.AddDays(i));
        return MonthDays.Count > 0 ? days.Where(d => HasMonthDay(d) && HasWeekday(d))
            : Days.Count > 0 ? MatchOrdinals(days)
            : days.Where(d => d.Day == start.Day);
    }

    /// <summary>Weekdays of a month or year, such as every Monday or only the last one.</summary>
    private IEnumerable<DateTime> MatchOrdinals(IEnumerable<DateTime> period)
    {
        var days = period.ToList();
        return days.Where((day, index) => Days.Any(rule =>
        {
            var fromStart = (index / 7) + 1;
            var fromEnd = -((days.Count - 1 - index) / 7) - 1;
            return rule.Day == day.DayOfWeek && (rule.Ordinal == 0 || rule.Ordinal == fromStart || rule.Ordinal == fromEnd);
        }));
    }

    private IEnumerable<DateTime> PickPositions(IEnumerable<DateTime> days)
    {
        if (Positions.Count == 0)
        {
            return days;
        }

        var all = days.ToList();
        return all.Where((_, i) => Positions.Contains(i + 1) || Positions.Contains(i - all.Count));
    }

    private bool IsAllowed(DateTime day) => HasMonth(day) && HasMonthDay(day) && HasWeekday(day);

    private bool HasMonth(DateTime day) => Months.Count == 0 || Months.Contains(day.Month);

    private bool HasMonthDay(DateTime day) =>
        MonthDays.Count == 0
        || MonthDays.Contains(day.Day)
        || MonthDays.Contains(day.Day - DateTime.DaysInMonth(day.Year, day.Month) - 1);

    private bool HasWeekday(DateTime day) => Days.Count == 0 || Days.Any(rule => rule.Day == day.DayOfWeek);
}
