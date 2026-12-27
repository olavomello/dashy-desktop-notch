using Dashy.Core.Calendar;

namespace Dashy.Core.Tests.Calendar;

public class AgendaTests
{
    private static readonly DateTimeOffset Start = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly CalendarEvent Meeting = new("Reunião", Start, Start.AddHours(1), IsAllDay: false, JoinLink: null);

    [Theory]
    [InlineData(-300, false)]
    [InlineData(-299, true)]
    [InlineData(0, true)]
    [InlineData(59, true)]
    [InlineData(60, false)]
    public void Calls_attention_just_before_the_start(int seconds, bool expected) =>
        Assert.Equal(expected, Agenda.Close([Meeting], Start.AddSeconds(seconds)) is not null);

    [Fact]
    public void Never_calls_attention_to_whole_days() =>
        Assert.Null(Agenda.Close([Meeting with { IsAllDay = true }], Start));

    [Fact]
    public void Leaves_out_what_is_over()
    {
        Assert.Single(Agenda.Upcoming([Meeting], Start.AddMinutes(59)));
        Assert.Empty(Agenda.Upcoming([Meeting], Start.AddMinutes(60)));
    }
}
