using Dashy.Core.Calendar;

namespace Dashy.Core.Tests.Calendar;

public class IcsCalendarTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IcsCalendar Read(params string[] events) =>
        IcsCalendar.Parse($"BEGIN:VCALENDAR\r\nVERSION:2.0\r\n{string.Concat(events)}END:VCALENDAR\r\n", Token);

    private static string Event(params string[] lines) =>
        $"BEGIN:VEVENT\r\nUID:a\r\nSUMMARY:Teste\r\n{string.Join("\r\n", lines)}\r\nEND:VEVENT\r\n";

    private static DateTimeOffset Utc(string time) => DateTimeOffset.Parse(time + "Z", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Starts in UTC, or in the reader's local date for all-day events.</summary>
    private static string Starts(IcsCalendar calendar, string from, string to) => string.Join(" ", calendar
        .Between(Utc(from), Utc(to), SaoPaulo, Token)
        .Select(e => e.IsAllDay ? $"{e.Start:MM-dd}" : $"{e.Start.UtcDateTime:MM-dd'T'HH:mm}"));

    [Fact]
    public void Reads_a_single_event()
    {
        var calendar = Read(Event(
            "DTSTART:20270104T120000Z",
            "DTEND:20270104T130000Z",
            "DESCRIPTION:Linha um\\, dois\\nhttps://meet.google.com/abc-",
            " defg-hij fim",
            "BEGIN:VALARM",
            "SUMMARY:Alarme",
            "END:VALARM"));

        var item = Assert.Single(calendar.Between(Utc("2027-01-04"), Utc("2027-01-05"), SaoPaulo, Token));

        Assert.Equal("Teste", item.Title);
        Assert.Equal(Utc("2027-01-04T12:00"), item.Start);
        Assert.Equal(Utc("2027-01-04T13:00"), item.End);
        Assert.False(item.IsAllDay);
        Assert.Equal("https://meet.google.com/abc-defg-hij", item.JoinLink?.AbsoluteUri);
    }

    [Fact]
    public void Keeps_the_local_time_when_the_clocks_change()
    {
        // New York changes to summer time on 2027-03-14, so the same local time moves in UTC.
        var calendar = Read(Event(
            "DTSTART;TZID=America/New_York:20270301T090000", "DTEND;TZID=America/New_York:20270301T100000", "RRULE:FREQ=WEEKLY"));

        Assert.Equal("03-08T14:00 03-15T13:00", Starts(calendar, "2027-03-07", "2027-03-20"));
    }

    [Fact]
    public void Handles_times_that_do_not_exist_or_happen_twice()
    {
        var calendar = Read(Event("DTSTART;TZID=America/New_York:20270313T023000", "RRULE:FREQ=DAILY;COUNT=2"));
        Assert.Equal("03-13T07:30 03-14T07:30", Starts(calendar, "2027-03-13", "2027-03-16"));

        calendar = Read(Event("DTSTART;TZID=America/New_York:20271107T013000"));
        Assert.Equal("11-07T05:30", Starts(calendar, "2027-11-07", "2027-11-08"));
    }

    [Fact]
    public void Floating_times_and_whole_days_use_the_reader_zone()
    {
        Assert.Equal("01-04T12:00", Starts(Read(Event("DTSTART:20270104T090000")), "2027-01-04", "2027-01-05"));

        var item = Assert.Single(Read(Event("DTSTART;VALUE=DATE:20270104", "DTEND;VALUE=DATE:20270106"))
            .Between(Utc("2027-01-05T12:00"), Utc("2027-01-06"), SaoPaulo, Token));
        Assert.True(item.IsAllDay);
        Assert.Equal(Utc("2027-01-04T03:00"), item.Start);
        Assert.Equal(Utc("2027-01-06T03:00"), item.End);
    }

    [Theory]
    [InlineData("FREQ=DAILY;INTERVAL=2;COUNT=3", "01-04 01-06 01-08")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO,WE;COUNT=4", "01-04 01-06 01-11 01-13")]
    [InlineData("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,SU;WKST=SU;COUNT=4", "01-04 01-17 01-18 01-31")]
    [InlineData("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,SU;COUNT=4", "01-04 01-10 01-18 01-24")]
    [InlineData("FREQ=MONTHLY;BYDAY=1MO", "01-04 02-01 03-01 04-05")]
    [InlineData("FREQ=MONTHLY;BYDAY=-1FR;COUNT=3", "01-04 01-29 02-26")]
    [InlineData("FREQ=MONTHLY;BYMONTHDAY=-1;COUNT=3", "01-04 01-31 02-28")]
    [InlineData("FREQ=MONTHLY;BYDAY=MO,TU,WE,TH,FR;BYSETPOS=-1;COUNT=3", "01-04 01-29 02-26")]
    [InlineData("FREQ=DAILY;UNTIL=20270106", "01-04 01-05 01-06")]
    [InlineData("FREQ=YEARLY;BYMONTH=1,3;BYDAY=2TU", "01-04 01-12 03-09")]
    [InlineData("FREQ=YEARLY;BYDAY=10MO", "01-04 03-08")]
    public void Repeats(string rule, string expected) =>
        Assert.Equal(expected, Starts(Read(Event("DTSTART;VALUE=DATE:20270104", $"RRULE:{rule}")), "2027-01-01", "2027-04-20"));

    [Fact]
    public void A_monthly_event_skips_months_without_that_day() =>
        Assert.Equal("01-31 03-31", Starts(Read(Event("DTSTART;VALUE=DATE:20270131", "RRULE:FREQ=MONTHLY")), "2027-01-01", "2027-04-20"));

    [Fact]
    public void A_leap_day_repeats_only_in_leap_years() =>
        Assert.Equal("02-29", Starts(Read(Event("DTSTART;VALUE=DATE:20240229", "RRULE:FREQ=YEARLY")), "2025-01-01", "2028-12-31"));

    [Fact]
    public void The_limit_in_utc_is_inclusive()
    {
        var calendar = Read(Event(
            "DTSTART;TZID=America/Sao_Paulo:20270104T220000", "RRULE:FREQ=DAILY;UNTIL=20270107T010000Z"));

        Assert.Equal("01-05T01:00 01-06T01:00 01-07T01:00", Starts(calendar, "2027-01-01", "2027-02-01"));
    }

    [Fact]
    public void Applies_changes_to_single_occurrences()
    {
        var calendar = Read(
            Event("DTSTART:20270104T120000Z", "RRULE:FREQ=DAILY;COUNT=5", "EXDATE:20270105T120000Z", "RDATE:20270120T120000Z"),
            Event("DTSTART:20270106T180000Z", "RECURRENCE-ID:20270106T120000Z"),
            Event("DTSTART:20270107T120000Z", "RECURRENCE-ID:20270107T120000Z", "STATUS:CANCELLED"));

        Assert.Equal("01-04T12:00 01-06T18:00 01-08T12:00 01-20T12:00", Starts(calendar, "2027-01-01", "2027-02-01"));
    }

    [Fact]
    public void Shows_an_event_that_already_started()
    {
        var calendar = Read(Event("DTSTART:20270104T120000Z", "DURATION:PT2H", "RRULE:FREQ=DAILY"));

        Assert.Equal("01-06T12:00", Starts(calendar, "2027-01-06T13:00", "2027-01-06T20:00"));
        Assert.Equal("", Starts(calendar, "2027-01-06T14:00", "2027-01-06T20:00"));
    }

    [Theory]
    [InlineData("SUMMARY:Sem data")]
    [InlineData("DTSTART:20271399T990000Z")]
    [InlineData("DTSTART;TZID=Lugar/Nenhum:20270104T120000")]
    [InlineData("DTSTART:20270104T120000Z\r\nRRULE:FREQ=HOURLY")]
    [InlineData("DTSTART:20270104T120000Z\r\nRRULE:INTERVAL=0;FREQ=DAILY")]
    [InlineData("DTSTART:20270104T120000Z\r\nRRULE:COUNT=2")]
    [InlineData("DTSTART:20270104T120000Z\r\nDURATION:muito")]
    public void One_bad_event_does_not_spoil_the_others(string bad)
    {
        var calendar = Read(Event(bad), Event("DTSTART:20270104T120000Z"));

        Assert.Equal("01-04T12:00", Starts(calendar, "2027-01-01", "2027-02-01"));
        Assert.Equal(1, calendar.SkippedEvents);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>Entre na sua conta</html>")]
    public void Refuses_what_is_not_a_calendar(string text) => Assert.Throws<FormatException>(() => IcsCalendar.Parse(text, Token));

    [Fact]
    public void Survives_broken_structure()
    {
        var calendar = IcsCalendar.Parse("BEGIN:VCALENDAR\nEND:X\nEND:Y\n:\n;;;\nBEGIN:VEVENT\nDTSTART", Token);

        Assert.Empty(calendar.Between(Utc("2027-01-01"), Utc("2028-01-01"), SaoPaulo, Token));
    }

    [Fact]
    public void A_rule_that_never_matches_ends()
    {
        var calendar = Read(Event("DTSTART;VALUE=DATE:18010101", "RRULE:FREQ=DAILY;BYMONTH=2;BYMONTHDAY=31"));

        Assert.Equal("", Starts(calendar, "2027-01-01", "2027-02-01"));
    }

    [Fact]
    public void Can_be_cancelled()
    {
        var calendar = Read(Event("DTSTART:20270104T120000Z", "RRULE:FREQ=DAILY"));

        Assert.Throws<OperationCanceledException>(
            () => calendar.Between(Utc("2027-01-01"), Utc("2027-02-01"), SaoPaulo, new CancellationToken(canceled: true)));
    }
}
