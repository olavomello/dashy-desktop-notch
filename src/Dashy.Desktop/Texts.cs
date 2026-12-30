using Dashy.App;
using Dashy.App.Captions;

namespace Dashy.Desktop;

/// <summary>Texts that differ from the Windows app. The others come from <see cref="Dashy.App.Strings"/>.</summary>
internal static class Texts
{
    public const string OpensAtLogin = "Open when I sign in";
    public const string Monitor = "Monitor";
    public const string CardTheme = "Card theme";
    public const string CalendarAddress = "Paste the address of a calendar in iCal format:";
    public const string CalendarHowTo = "In Google Calendar, it is the “Secret address in iCal format”, in the settings of your calendar.";
    public const string CalendarKept = "The access to your calendar stays in a file that only your user can open.";
    public const string Dismiss = "Close this message";
    public const string CaptionSameLanguage = "Same as this computer";

    /// <summary>macOS lets an app ask for this, and only some apps that share the screen respect it.</summary>
    public const string PrompterPrivateMac = "Hidden works only with some apps that share the screen, and the newest versions of macOS may show it anyway. Try it before you count on it. Mirror is for the glass of a real teleprompter.";
    public const string PrompterPrivateLinux = "On Linux, people watching your shared screen see it too. To avoid it, share only one window. Mirror is for the glass of a real teleprompter.";

    private const string MacPermission = "macOS asks once if Dashy may hear this computer. To change it, open System Settings, Privacy & Security, Screen & System Audio Recording.";

    public static readonly string PrompterPrivateHint = OperatingSystem.IsMacOS() ? PrompterPrivateMac : PrompterPrivateLinux;

    public static readonly string CaptionPrivacy = OperatingSystem.IsMacOS() ? $"{Strings.CaptionPrivacy} {MacPermission}" : Strings.CaptionPrivacy;

    public static readonly ListenTexts Listening = OperatingSystem.IsMacOS()
        ? new("This Mac cannot make captions.", "Could not hear this Mac. It needs macOS 14.2 or later.", "Listening. No captions? See if macOS lets Dashy hear, in Settings.")
        : new("This computer cannot make captions. It may need libgomp1.", "Could not hear the computer. It needs PulseAudio or PipeWire, with libpulse0.", Strings.Listening);
}
