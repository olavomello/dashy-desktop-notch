using System.Collections.Immutable;

namespace Dashy.Core.Shelf;

public sealed record ShelfItem(Guid Id, string Path);

public sealed record ShelfData
{
    public ImmutableList<ShelfItem> Items { get; init; } = [];

    /// <summary>Drops entries that a hand-edited file could make unusable.</summary>
    public ShelfData Sanitize() => new()
    {
        Items = (Items ?? [])
            .Where(i => i is not null && FileShelf.IsUsable(i.Path))
            .DistinctBy(i => i.Path, StringComparer.OrdinalIgnoreCase)
            .Take(FileShelf.MaxItems)
            .ToImmutableList(),
    };
}

/// <summary>References to files and folders, newest first. It never touches the files themselves.</summary>
public sealed class FileShelf(ShelfData initial)
{
    public const int MaxItems = 50;

    public event EventHandler? Changed;

    public ShelfData Data { get; private set; } = initial;

    /// <summary>Adds what is not there yet. Beyond the limit, the oldest ones leave the shelf.</summary>
    public void Add(IEnumerable<string> paths)
    {
        var added = paths
            .Where(IsUsable)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(path => !Data.Items.Exists(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase)))
            .Select(path => new ShelfItem(Guid.NewGuid(), path))
            .ToList();
        if (added.Count > 0)
        {
            Set([.. added.Concat(Data.Items).Take(MaxItems)]);
        }
    }

    public void Remove(Guid id) => Set(Data.Items.RemoveAll(i => i.Id == id));

    public void Clear() => Set([]);

    internal static bool IsUsable(string? path) => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path);

    private void Set(ImmutableList<ShelfItem> items)
    {
        Data = new ShelfData { Items = items };
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
