namespace Dashy.Core.Storage;

/// <summary>Where settings, module data and the log are.</summary>
public static class DataFolder
{
    /// <summary>Optional folder, instead of the user's application data.</summary>
    public const string Variable = "DASHY_DATA_FOLDER";

    public static string Path => Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } folder
        ? folder
        : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dashy");
}
