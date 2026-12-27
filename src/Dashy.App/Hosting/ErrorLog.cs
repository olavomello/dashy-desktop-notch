using System.Globalization;
using System.IO;

namespace Dashy.App.Hosting;

/// <summary>
/// Local log of failures. It records the kind of error only, never its message, because messages
/// can carry file names and other private data.
/// </summary>
internal sealed class ErrorLog(string path)
{
    private const long MaxBytes = 256 * 1024;

    public void Write(string operation, Exception error)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (new FileInfo(path) is { Exists: true, Length: > MaxBytes })
            {
                File.Delete(path);
            }

            var line = string.Create(CultureInfo.InvariantCulture, $"{DateTime.UtcNow:O} {operation}: {error.GetType().Name} 0x{error.HResult:X8}{Environment.NewLine}");
            File.AppendAllText(path, line);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A log that cannot be written must not take the app down with it.
        }
    }
}
