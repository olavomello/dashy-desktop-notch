using System.Runtime.InteropServices;
using Dashy.Core.Platform;

namespace Dashy.Windows;

/// <summary>What is different in the copy that comes from the Microsoft Store (ADR 0017).</summary>
public static class StorePackage
{
    private const int NoPackage = 15700;

    /// <summary>True when this copy came from the Store, which installs, updates and removes it.</summary>
    public static bool IsPresent { get; } = HasPackage();

    public static IStartupService CreateStartup() => IsPresent ? new StoreStartupService() : new StartupService();

    /// <summary>
    /// Where other programs find a program of this app. The folder of the package changes with every version, so there
    /// Windows offers the program at another place, which stays.
    /// </summary>
    public static string PathOf(string program) => PathOf(program, IsPresent);

    internal static string PathOf(string program, bool isPackage) => isPackage
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", program)
        : Path.Combine(AppContext.BaseDirectory, program);

    private static bool HasPackage()
    {
        var length = 0;
        return GetCurrentPackageFullName(ref length, 0) != NoPackage;
    }

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetCurrentPackageFullName(ref int length, nint name);
}
