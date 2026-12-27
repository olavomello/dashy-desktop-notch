using Dashy.Core.Calendar;

namespace Dashy.Core.Tests.Calendar;

public class MeetingLinkTests
{
    [Theory]
    [InlineData("Entre em https://us02web.zoom.us/j/123?pwd=a&amp;b=c.", "https://us02web.zoom.us/j/123?pwd=a&b=c")]
    [InlineData("<a href=\"https://teams.microsoft.com/l/meetup-join/x\">Entrar</a>", "https://teams.microsoft.com/l/meetup-join/x")]
    [InlineData("https://exemplo.com/a https://meet.google.com/abc", "https://meet.google.com/abc")]
    public void Finds_known_services(string text, string expected) =>
        Assert.Equal(expected, MeetingLink.Find("", text)?.AbsoluteUri);

    [Theory]
    [InlineData("http://meet.google.com/abc")]
    [InlineData("https://meet.google.com@malicioso.com/abc")]
    [InlineData("https://meet.google.com.malicioso.com/abc")]
    [InlineData("https://falsozoom.us/j/1")]
    [InlineData("https://zoom.us:8443/j/1")]
    [InlineData("file://meet.google.com/abc")]
    [InlineData("https://zoom.us")]
    public void Ignores_everything_else(string text) => Assert.Null(MeetingLink.Find(text));
}
