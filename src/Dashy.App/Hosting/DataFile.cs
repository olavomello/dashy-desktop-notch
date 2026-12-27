using System.IO;
using Dashy.Core.Storage;

namespace Dashy.App.Hosting;

/// <summary>Loads and saves the data of one module, telling the user when something goes wrong.</summary>
/// <param name="store">Where the data lives.</param>
/// <param name="name">Name shown to the user.</param>
/// <param name="log">Log of failures.</param>
/// <param name="warn">Shows a message to the user.</param>
internal sealed class DataFile<T>(JsonStore<T> store, string name, ErrorLog log, Action<string> warn)
    where T : class, new()
{
    private bool _isUnreadable;
    private bool _hasWarned;

    public T Load()
    {
        var result = store.Load();
        _isUnreadable = result.Status == LoadStatus.Unreadable;
        if (result.Status == LoadStatus.SetAside)
        {
            warn($"{name}: {Strings.DataWasInvalid}");
        }
        else if (_isUnreadable)
        {
            warn($"{name}: {Strings.DataUnreadable}");
        }

        return result.Value;
    }

    /// <summary>Never overwrites a file that could not be read, since it may still hold good data.</summary>
    public void Save(T value)
    {
        if (_isUnreadable)
        {
            return;
        }

        try
        {
            store.Save(value);
            _hasWarned = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Write("save data", e);
            if (!_hasWarned)
            {
                _hasWarned = true;
                warn($"{name}: {Strings.DataNotSaved}");
            }
        }
    }
}
