using Dashy.Core.Calendar;

namespace Dashy.Core.Tests.Calendar;

public class GoogleCalendarPageTests
{
    private const string Base = "https://calendar.google.com/calendar/";

    [Theory]
    [InlineData("ana@exemplo.com", "r/settings/calendar/YW5hQGV4ZW1wbG8uY29t")]
    [InlineData(" bia@exemplo.com ", "r/settings/calendar/YmlhQGV4ZW1wbG8uY29t")]
    [InlineData("a@exemplo.com", "r/settings/calendar/YUBleGVtcGxvLmNvbQ")]
    [InlineData("", "r/settings")]
    [InlineData("ana", "r/settings")]
    [InlineData("a b@exemplo.com", "r/settings")]
    public void Opens_the_settings_of_the_calendar(string email, string expected) =>
        Assert.Equal(Base + expected, GoogleCalendarPage.For(email).AbsoluteUri);

    [Theory]
    [InlineData(Base + "ical/ana%40exemplo.com/private-0a1b2c/basic.ics", GoogleAddress.Secret)]
    [InlineData("  " + Base + "ical/ana%40exemplo.com/private-0a1b2c/basic.ics\r\n", GoogleAddress.Secret)]
    [InlineData(Base + "ical/ana%40exemplo.com/public/basic.ics", GoogleAddress.Public)]
    [InlineData(Base + "embed?src=ana%40exemplo.com", GoogleAddress.Other)]
    [InlineData("https://calendar.google.com.exemplo.com/calendar/ical/a/private-0a/basic.ics", GoogleAddress.Other)]
    [InlineData("http://calendar.google.com/calendar/ical/a/private-0a/basic.ics", GoogleAddress.Other)]
    [InlineData("veja " + Base + "ical/a/private-0a/basic.ics", GoogleAddress.Other)]
    [InlineData("", GoogleAddress.Other)]
    public void Recognizes_only_calendar_addresses(string text, GoogleAddress expected) =>
        Assert.Equal(expected, GoogleCalendarPage.Identify(text));
}
