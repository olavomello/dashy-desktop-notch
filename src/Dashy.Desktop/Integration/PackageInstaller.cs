using System.Diagnostics;
using System.Runtime.InteropServices;
using Dashy.App.Hosting;

namespace Dashy.Desktop.Integration;

/// <summary>Replaces the app on macOS, or asks the system to update the package on Linux.</summary>
internal static class PackageInstaller
{
    /// <summary>Null when this copy did not come from a package, so it cannot be updated by one.</summary>
    public static IUpdateInstaller? ForThisSystem()
    {
        var program = Environment.ProcessPath!;
        if (OperatingSystem.IsMacOS())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return MacInstaller.AppOf(program, home) is { } app ? new MacInstaller(app) : null;
        }

        return OperatingSystem.IsLinux() && program == LinuxInstaller.Program ? new LinuxInstaller() : null;
    }

    /// <summary>The app is open, so what comes next waits for it to close.</summary>
    internal static void StartScript(string script, params string[] arguments)
    {
        var start = new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
        foreach (var argument in (string[])["-c", script, "dashy-update", Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture), .. arguments])
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start);
    }
}

internal sealed class MacInstaller(string app) : IUpdateInstaller
{
    public string FileName => RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "Dashy-Mac-Apple-chip.dmg" : "Dashy-Mac-Intel.dmg";

    /// <summary>The app that the program is in, when it is where people put it.</summary>
    public static string? AppOf(string program, string home) =>
        new[] { "/Applications/Dashy.app", $"{home}/Applications/Dashy.app" }
            .FirstOrDefault(a => program == $"{a}/Contents/MacOS/Dashy.Desktop");

    public Task<bool> InstallAsync(string file)
    {
        using var stream = typeof(MacInstaller).Assembly.GetManifestResourceStream("update-mac.sh")!;
        using var reader = new StreamReader(stream);
        PackageInstaller.StartScript(reader.ReadToEnd(), file, app);
        return Task.FromResult(true);
    }
}

/// <summary>The packages belong to the system, so Linux asks for the password of the user.</summary>
internal sealed class LinuxInstaller : IUpdateInstaller
{
    public const string Program = "/opt/dashy/Dashy.Desktop";

    private readonly bool _isDebian = File.Exists("/var/lib/dpkg/info/dashy.list");

    public string FileName => _isDebian ? "Dashy-Linux.deb" : "Dashy-Linux.rpm";

    public async Task<bool> InstallAsync(string file)
    {
        using var install = Process.Start("pkexec", [_isDebian ? "/usr/bin/apt-get" : "/usr/bin/dnf", "install", "-y", file]);
        await install.WaitForExitAsync();
        if (install.ExitCode != 0)
        {
            return false;
        }

        PackageInstaller.StartScript("""while kill -0 "$1" 2> /dev/null; do sleep 0.2; done; exec "$2" """, Program);
        return true;
    }
}
