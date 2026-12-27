using Dashy.App.Hosting;
using Dashy.App.Modules;
using Dashy.Core.Calendar;

namespace Dashy.App.Tests.Modules;

public class EventTextTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);

    private static CalendarEvent StartingIn(double minutes) =>
        new("a", Now.AddMinutes(minutes), Now.AddMinutes(minutes + 30), IsAllDay: false, JoinLink: null);

    [Theory]
    [InlineData(-1, "agora")]
    [InlineData(0, "agora")]
    [InlineData(0.5, "em 1 min")]
    [InlineData(4.2, "em 5 min")]
    [InlineData(59, "em 59 min")]
    [InlineData(130, "em 2 h")]
    public void Counts_down(double minutes, string expected) =>
        Assert.Equal(expected, EventText.Countdown(StartingIn(minutes), Now));

    [Theory]
    [InlineData(60 * 8, "hoje, até")]
    [InlineData(60 * 24, "amanhã, até")]
    [InlineData(60 * 48, "qua., 6 jan., até")]
    [InlineData(30, "em 30 min, até")]
    public void Names_the_day(double minutes, string expected) =>
        Assert.StartsWith(expected, EventText.Details(StartingIn(minutes), Now, TimeZoneInfo.Utc));

    [Fact]
    public void Whole_days_have_no_time()
    {
        var item = StartingIn(-60) with { IsAllDay = true };

        Assert.Equal("hoje, dia todo", EventText.Details(item, Now, TimeZoneInfo.Utc));
        Assert.Equal("", EventText.Time(item, TimeZoneInfo.Utc));
    }

    [Fact]
    public void Tells_the_age_only_after_a_failure()
    {
        var good = new CalendarStatus([], Now.AddMinutes(-90), HasFailed: false, 0);

        Assert.Null(EventText.Problem(good, Now));
        Assert.Equal("Sem conseguir atualizar há 1 h", EventText.Problem(good with { HasFailed = true }, Now));
        Assert.Equal("Eventos que não consegui ler: 2", EventText.Problem(good with { SkippedEvents = 2 }, Now));
    }
}
