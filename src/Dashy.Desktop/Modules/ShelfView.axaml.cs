using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Dashy.App;
using Dashy.Core.Shelf;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Modules;

internal sealed partial class ShelfView : UserControl
{
    /// <summary>A shorter movement is still a click.</summary>
    private const double DragThreshold = 5;

    private readonly FileShelf _shelf;
    private (ShelfEntry Entry, PointerPressedEventArgs Press)? _pressed;

    public ShelfView(FileShelf shelf)
    {
        _shelf = shelf;
        InitializeComponent();
        ClearButton.Click += (_, _) => _shelf.Clear();
    }

    public void Show(IReadOnlyList<ShelfEntry> entries)
    {
        Entries.ItemsSource = entries;
        EmptyArea.IsVisible = entries.Count == 0;
        FilledArea.IsVisible = entries.Count > 0;
        CountText.Text = entries.Count == 1
            ? Strings.ShelfOneFile
            : string.Format(CultureInfo.InvariantCulture, Strings.ShelfManyFiles, entries.Count);
    }

    private static ShelfEntry EntryOf(object? sender) => (ShelfEntry)((StyledElement)sender!).DataContext!;

    private void OnTilePressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pressed = (EntryOf(sender), e);
            e.Handled = true;
        }
    }

    private void OnTileReleased(object? sender, PointerReleasedEventArgs e) => _pressed = null;

    private async void OnTileMoved(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } pressed || pressed.Entry.IsMissing)
        {
            return;
        }

        var distance = e.GetPosition(this) - pressed.Press.GetPosition(this);
        if (Math.Abs(distance.X) < DragThreshold && Math.Abs(distance.Y) < DragThreshold)
        {
            return;
        }

        _pressed = null;
        await DragAsync(pressed.Entry, pressed.Press);
    }

    private async Task DragAsync(ShelfEntry entry, PointerPressedEventArgs press)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage)
        {
            return;
        }

        IStorageItem? file = entry.Kind == PathKind.Folder
            ? await storage.TryGetFolderFromPathAsync(entry.Item.Path)
            : await storage.TryGetFileFromPathAsync(entry.Item.Path);
        if (file is null)
        {
            return;
        }

        using var data = new DataTransfer();
        data.Add(DataTransferItem.CreateFile(file));
        FileDrop.IsOwnDrag = true;
        try
        {
            // Without move, no app can take the original away.
            await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Copy | DragDropEffects.Link);
        }
        finally
        {
            FileDrop.IsOwnDrag = false;
        }
    }

    private void OnRemoved(object? sender, RoutedEventArgs e) => _shelf.Remove(EntryOf(sender).Item.Id);
}
