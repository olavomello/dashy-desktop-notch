using Dashy.Core.Platform;
using Microsoft.Win32;

namespace Dashy.Windows;

/// <summary>Starts the app with Windows through the current user's Run key.</summary>
public sealed class StartupService : IStartupService
{
    internal const string ValueName = "Dashy";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private readonly string _keyPath;
    private readonly string _command;

    public StartupService()
        : this(RunKeyPath, BuildCommand(Environment.ProcessPath))
    {
    }

    /// <param name="keyPath">Path under the current user's registry root.</param>
    internal StartupService(string keyPath, string command)
    {
        _keyPath = keyPath;
        _command = command;
    }

    /// <summary>False when the entry points to another copy of the app, since this one would not start.</summary>
    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
            return string.Equals(key?.GetValue(ValueName) as string, _command, StringComparison.OrdinalIgnoreCase);
        }
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            using var key = Registry.CurrentUser.CreateSubKey(_keyPath);
            key.SetValue(ValueName, _command, RegistryValueKind.String);
        }
        else
        {
            using var key = Registry.CurrentUser.OpenSubKey(_keyPath, writable: true);
            key?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    internal static string BuildCommand(string? processPath) =>
        string.IsNullOrEmpty(processPath)
            ? throw new InvalidOperationException("The path of the running app is unknown.")
            : $"\"{processPath}\"";
}
