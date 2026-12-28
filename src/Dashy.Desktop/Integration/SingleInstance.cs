namespace Dashy.Desktop.Integration;

/// <summary>Two copies over the same data would overwrite each other.</summary>
internal static class SingleInstance
{
    /// <summary>Holds the folder until disposed, or until the process ends. Null when another copy already has it.</summary>
    public static IDisposable? TryTake(string folder)
    {
        Directory.CreateDirectory(folder);
        try
        {
            return new FileStream(Path.Combine(folder, "dashy.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }
    }
}
