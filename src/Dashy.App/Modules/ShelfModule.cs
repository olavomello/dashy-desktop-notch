using System.Windows;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.Core.Notch;
using Dashy.Core.Shelf;

namespace Dashy.App.Modules;

internal sealed class ShelfModule : INotchModule
{
    private readonly FileShelf _shelf;
    private readonly ShelfView _view;
    private Dictionary<string, PathDetails> _found = [];
    private int _version;

    public ShelfModule(DataFile<ShelfData> file)
    {
        _shelf = new FileShelf(file.Load());
        _view = new ShelfView(_shelf);
        _shelf.Changed += (_, _) => file.Save(_shelf.Data);
        _shelf.Changed += (_, _) => Refresh();
        _view.IsVisibleChanged += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>The shelf is always there, so nothing about it changes.</summary>
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    public ModuleKind Kind => ModuleKind.Shelf;

    public string Name => Strings.Shelf;

    public string Glyph => "\uE8B7";

    public FrameworkElement View => _view;

    public FrameworkElement? ActivityView => null;

    public bool IsAvailable => true;

    public bool HasActivity => false;

    public bool HasFailed => false;

    public void Add(IEnumerable<string> paths) => _shelf.Add(paths);

    public void Dispose() => _version++;

    /// <summary>Shows the shelf at once and marks what is missing when the answer arrives.</summary>
    private async void Refresh()
    {
        Show();
        if (!_view.IsVisible)
        {
            return;
        }

        var version = ++_version;
        var paths = _shelf.Data.Items.Select(i => i.Path).ToList();
        var found = await Task.Run(() => paths.ToDictionary(p => p, PathDetails.Read));
        if (version == _version)
        {
            _found = found;
            Show();
        }
    }

    private void Show() => _view.Show([.. _shelf.Data.Items.Select(i => new ShelfEntry(i, _found.GetValueOrDefault(i.Path, PathDetails.Unknown)))]);
}
