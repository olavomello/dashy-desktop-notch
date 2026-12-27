using System.Text;
using System.Text.RegularExpressions;

namespace Dashy.Core.Calendar;

/// <summary>What an address copied from the Google Calendar settings is.</summary>
public enum GoogleAddress
{
    Other,
    Secret,
    Public,
}

/// <summary>Knows the Google Calendar page that shows the addresses of a calendar.</summary>
public static partial class GoogleCalendarPage
{
    private const string Settings = "https://calendar.google.com/calendar/r/settings";

    /// <summary>
    /// The settings of the main calendar of an account, or the general settings when the e-mail is not usable.
    /// Google does not document this address, so nothing else may depend on it.
    /// </summary>
    public static Uri For(string email)
    {
        var id = email.Trim();
        return Email().IsMatch(id)
            ? new Uri($"{Settings}/calendar/{Convert.ToBase64String(Encoding.UTF8.GetBytes(id)).TrimEnd('=').Replace('+', '-').Replace('/', '_')}")
            : new Uri(Settings);
    }

    /// <summary>Tells whether a copied text is exactly one of the iCal addresses of a calendar.</summary>
    public static GoogleAddress Identify(string text) =>
        Address().Match(text.Trim()) is not { Success: true } match ? GoogleAddress.Other
            : match.Groups["secret"].Success ? GoogleAddress.Secret
            : GoogleAddress.Public;

    [GeneratedRegex(@"\A[^@\s]{1,64}@[^@\s]{1,255}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex(
        @"\Ahttps://calendar\.google\.com/calendar/ical/[^/\s?#]{1,400}/((?<secret>private-[0-9a-z]{1,100})|public)/basic\.ics\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Address();
}
