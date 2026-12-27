using System.Text.Json;
using Dashy.Core.Calendar;

namespace Dashy.Core.Tests.Calendar;

public class GoogleEventsTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("t", TimeSpan.FromHours(-3), "t", "t");

    private static GoogleEvents Parse(string items, string rest = "") =>
        GoogleEvents.Parse($$"""{ "items": [{{items}}]{{rest}} }""", Zone);

    [Fact]
    public void Reads_an_event_with_its_meeting()
    {
        var read = Parse("""
            { "status": "confirmed", "summary": "Reunião", "start": { "dateTime": "2027-01-04T09:00:00-03:00" },
              "end": { "dateTime": "2027-01-04T10:00:00-03:00" }, "hangoutLink": "https://meet.google.com/abc-defg-hij" }
            """);

        var item = Assert.Single(read.Events);
        Assert.Equal("Reunião", item.Title);
        Assert.Equal(new DateTimeOffset(2027, 1, 4, 12, 0, 0, TimeSpan.Zero), item.Start);
        Assert.Equal(TimeSpan.FromHours(1), item.End - item.Start);
        Assert.False(item.IsAllDay);
        Assert.Equal("https://meet.google.com/abc-defg-hij", item.JoinLink?.AbsoluteUri);
        Assert.Null(read.NextPage);
    }

    [Fact]
    public void Whole_days_start_at_midnight_where_the_reader_is()
    {
        var item = Assert.Single(Parse("""{ "start": { "date": "2027-01-04" }, "end": { "date": "2027-01-05" } }""").Events);

        Assert.True(item.IsAllDay);
        Assert.Equal(new DateTimeOffset(2027, 1, 4, 3, 0, 0, TimeSpan.Zero), item.Start);
        Assert.Equal("", item.Title);
    }

    [Fact]
    public void Finds_the_link_of_another_meeting_service()
    {
        var item = Assert.Single(Parse("""
            { "start": { "date": "2027-01-04" }, "end": { "date": "2027-01-05" },
              "conferenceData": { "entryPoints": [{ "uri": "tel:+55" }, { "uri": "https://us02web.zoom.us/j/1" }] } }
            """).Events);

        Assert.Equal("https://us02web.zoom.us/j/1", item.JoinLink?.AbsoluteUri);
    }

    [Fact]
    public void Leaves_out_cancelled_and_counts_broken_events()
    {
        var read = Parse("""
            { "status": "cancelled" }, { "summary": "sem hora" }, 5,
            { "start": { "dateTime": "ontem" }, "end": { "dateTime": "hoje" } },
            { "start": { "date": "2027-01-05" }, "end": { "date": "2027-01-04" } }
            """, """, "nextPageToken": "p2" """);

        Assert.Empty(read.Events);
        Assert.Equal(4, read.Skipped);
        Assert.Equal("p2", read.NextPage);
    }

    [Theory]
    [InlineData("<html>")]
    [InlineData("[]")]
    [InlineData("")]
    public void Refuses_other_content(string text) =>
        Assert.ThrowsAny<JsonException>(() => GoogleEvents.Parse(text, Zone));
}
