using System.Text.Json;

namespace Dashy.Core.Settings;

public enum SettingsLoadStatus
{
    Loaded,

    /// <summary>First run: there is no file yet.</summary>
    Missing,

    /// <summary>The content was invalid. It was set aside and defaults are in use.</summary>
    SetAside,

    /// <summary>The file could not be read. It was left untouched and defaults are in use.</summary>
    Unreadable,
}

public sealed record SettingsLoadResult(AppSettings Settings, SettingsLoadStatus Status);

/// <summary>Keeps the settings in a local JSON file.</summary>
public sealed class SettingsStore(string path, TimeProvider time)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public SettingsLoadResult Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options);
            return settings is null ? SetAside() : new(settings.Sanitize(), SettingsLoadStatus.Loaded);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(new AppSettings(), SettingsLoadStatus.Missing);
        }
        catch (JsonException)
        {
            return SetAside();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(new AppSettings(), SettingsLoadStatus.Unreadable);
        }
    }

    /// <summary>Writes to a temporary file first, so a failure keeps the previous version intact.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or folder is not writable.</exception>
    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, settings, Options);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private SettingsLoadResult SetAside()
    {
        try
        {
            File.Move(path, $"{path}.invalid-{time.GetUtcNow():yyyyMMddHHmmssfff}");
            return new(new AppSettings(), SettingsLoadStatus.SetAside);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(new AppSettings(), SettingsLoadStatus.Unreadable);
        }
    }
}
