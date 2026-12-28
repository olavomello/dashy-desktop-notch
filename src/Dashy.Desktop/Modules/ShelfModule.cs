using Avalonia.Controls;
using Dashy.App;
using Dashy.App.Hosting;
using Dashy.Core.Notch;
using Dashy.Core.Shelf;
using Dashy.Desktop.Panel;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Modules;

internal enum PathKind
{
    Unknown,
    Missing,
    File,
    Folder,
}

/// <summary>One file as shown on the shelf.</summary>
internal sealed record ShelfEntry(ShelfItem Item, PathKind Kind)
{
    public string Name => Path.GetFileName(Path.TrimEndingDirectorySeparator(Item.Path)) is { Length: > 0 } name ? name : Item.Path;

    public string Details => IsMissing ? $"{Item.Path}: {Strings.ShelfMissing}" : Item.Path;

    public bool IsMissing => Kind == PathKind.Missing;

    public double Opacity => IsMissing ? 0.35 : 1;

    public IconKind Icon => Kind == PathKind.Folder ? IconKind.Folder : IconKind.File;

    /// <summary>May take long on a network path, so keep it away from the UI thread.</summary>
    public static PathKind Read(string path) =>
        File.Exists(path) ? PathKind.File : Directory.Exists(path) ? PathKind.Folder : PathKind.Missing;
}

internal sealed class ShelfModule : INotchModule
{
    private readonly FileShelf _shelf;
    private readonly ShelfView _view;
    private Dictionary<string, PathKind> _found = [];
    private int _version;

    public ShelfModule(DataFile<ShelfData> file)
    {
        _shelf = new FileShelf(file.Load());
        _view = new ShelfView(_shelf);
        _shelf.Changed += (_, _) => file.Save(_shelf.Data);
        _shelf.Changed += (_, _) => Refresh();
        _view.AttachedToVisualTree += (_, _) => Refresh();
        Show();
    }

    /// <summary>The shelf is always there, so nothing about it changes.</summary>
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    public event EventHandler<MascotMood>? Reacted
    {
        add { }
        remove { }
    }

    public ModuleKind Kind => ModuleKind.Shelf;

    public string Name => Strings.Shelf;

    public IconKind Icon => IconKind.Folder;

    public Control View => _view;

    public void Add(IEnumerable<string> paths) => _shelf.Add(paths);

    public void Dispose() => _version++;

    /// <summary>Shows the shelf at once and marks what is missing when the answer arrives.</summary>
    private async void Refresh()
    {
        Show();
        var version = ++_version;
        var paths = _shelf.Data.Items.Select(i => i.Path).ToList();
        var found = await Task.Run(() => paths.ToDictionary(p => p, ShelfEntry.Read));
        if (version == _version)
        {
            _found = found;
            Show();
        }
    }

    private void Show() => _view.Show([.. _shelf.Data.Items.Select(i => new ShelfEntry(i, _found.GetValueOrDefault(i.Path)))]);
}
