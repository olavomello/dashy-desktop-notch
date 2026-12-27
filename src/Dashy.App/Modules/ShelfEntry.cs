using System.IO;
using System.Windows.Media;
using Dashy.App.Shell;
using Dashy.Core.Shelf;

namespace Dashy.App.Modules;

internal enum PathKind
{
    Unknown,
    Missing,
    File,
    Folder,
}

/// <summary>What the disk says about a path.</summary>
internal sealed record PathDetails(PathKind Kind, ImageSource? Icon)
{
    public static readonly PathDetails Unknown = new(PathKind.Unknown, null);

    /// <summary>May take long on a network path, so keep it away from the UI thread.</summary>
    public static PathDetails Read(string path)
    {
        var kind = File.Exists(path) ? PathKind.File : Directory.Exists(path) ? PathKind.Folder : PathKind.Missing;
        return new(kind, kind == PathKind.Missing ? null : FileIcon.Of(path));
    }
}

/// <summary>One file as shown on the shelf.</summary>
internal sealed record ShelfEntry(ShelfItem Item, PathDetails Found)
{
    public string Name => Path.GetFileName(Path.TrimEndingDirectorySeparator(Item.Path)) is { Length: > 0 } name ? name : Item.Path;

    public string Details => IsMissing ? $"{Item.Path}: {Strings.ShelfMissing}" : Item.Path;

    public bool IsMissing => Found.Kind == PathKind.Missing;

    public ImageSource? Icon => Found.Icon;
}
