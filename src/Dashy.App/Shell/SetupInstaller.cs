using System.Diagnostics;
using System.IO;
using Dashy.App.Hosting;

namespace Dashy.App.Shell;

/// <summary>Updates with the same setup program that people download. It opens Dashy again at the end.</summary>
internal sealed class SetupInstaller : IUpdateInstaller
{
    /// <summary>OPEN is read by scripts/installers/dashy.iss.</summary>
    internal const string Arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /OPEN=1";

    /// <summary>Only a copy in the folder of the setup program can be updated by it, never one being developed.</summary>
    public static bool IsInstalled => IsSetupFolder(AppContext.BaseDirectory);

    public string FileName => "Dashy-Windows-Setup.exe";

    public Task<bool> InstallAsync(string file)
    {
        using var setup = Process.Start(new ProcessStartInfo(file, Arguments) { UseShellExecute = false });
        return Task.FromResult(setup is not null);
    }

    internal static bool IsSetupFolder(string folder) => string.Equals(
        Path.TrimEndingDirectorySeparator(folder),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Dashy"),
        StringComparison.OrdinalIgnoreCase);
}
