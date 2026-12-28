using System.Security;
using Dashy.Core.Platform;

namespace Dashy.Desktop.Integration;

/// <summary>Opens the app when the user signs in, by a file that the system reads.</summary>
/// <param name="file">Where the system looks for it.</param>
/// <param name="content">What it says.</param>
internal sealed class LoginItem(string file, string content) : IStartupService
{
    public const string Id = "io.github.olavomello.dashy";

    /// <summary>False after the app moved, since the file would open what is no longer there.</summary>
    public bool IsEnabled
    {
        get
        {
            try
            {
                return File.ReadAllText(file) == content;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }

    public static LoginItem ForThisSystem()
    {
        var program = Environment.ProcessPath!;
        return OperatingSystem.IsMacOS()
            ? new LoginItem(Path.Combine(Home(), "Library", "LaunchAgents", $"{Id}.plist"), LaunchAgent(program))
            : new LoginItem(Path.Combine(ConfigFolder(), "autostart", "dashy.desktop"), DesktopEntry(program));
    }

    public void SetEnabled(bool enabled)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (enabled)
        {
            File.WriteAllText(file, content);
        }
        else
        {
            File.Delete(file);
        }
    }

    internal static string LaunchAgent(string program) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0">
        <dict>
          <key>Label</key><string>{Id}</string>
          <key>ProgramArguments</key><array><string>{SecurityElement.Escape(program)}</string></array>
          <key>RunAtLoad</key><true/>
        </dict>
        </plist>

        """;

    /// <summary>The path is quoted twice: once for the value, and once for the command line in it.</summary>
    internal static string DesktopEntry(string program)
    {
        var argument = program.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("`", "\\`").Replace("$", "\\$").Replace("%", "%%");
        return $"""
            [Desktop Entry]
            Type=Application
            Name=Dashy
            Exec="{argument.Replace("\\", "\\\\")}"
            Terminal=false

            """;
    }

    private static string Home() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private static string ConfigFolder() => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
}
