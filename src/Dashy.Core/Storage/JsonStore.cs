using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dashy.Core.Storage;

public enum LoadStatus
{
    Loaded,

    /// <summary>First run: there is no file yet.</summary>
    Missing,

    /// <summary>The content was invalid. It was set aside and defaults are in use.</summary>
    SetAside,

    /// <summary>The file could not be read. It was left untouched and defaults are in use.</summary>
    Unreadable,
}

public sealed record LoadResult<T>(T Value, LoadStatus Status);

/// <summary>Keeps one value in a local JSON file.</summary>
/// <param name="path">Full path of the file.</param>
/// <param name="time">Clock used to name files that were set aside.</param>
/// <param name="sanitize">Replaces values that a hand-edited file could make unusable.</param>
public class JsonStore<T>(string path, TimeProvider time, Func<T, T> sanitize)
    where T : class, new()
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public LoadResult<T> Load()
    {
        try
        {
            var value = JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
            return value is null ? SetAside() : new(sanitize(value), LoadStatus.Loaded);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(new T(), LoadStatus.Missing);
        }
        catch (JsonException)
        {
            return SetAside();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(new T(), LoadStatus.Unreadable);
        }
    }

    /// <summary>Writes to a temporary file first, so a failure keeps the previous version intact.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or folder is not writable.</exception>
    public void Save(T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, value, Options);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private LoadResult<T> SetAside()
    {
        try
        {
            File.Move(path, $"{path}.invalid-{time.GetUtcNow():yyyyMMddHHmmssfff}");
            return new(new T(), LoadStatus.SetAside);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(new T(), LoadStatus.Unreadable);
        }
    }
}
