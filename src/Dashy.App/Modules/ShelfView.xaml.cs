using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Dashy.App.Shell;
using Dashy.Core.Shelf;

namespace Dashy.App.Modules;

internal sealed partial class ShelfView : UserControl
{
    private readonly FileShelf _shelf;
    private (ShelfEntry Entry, Point Start)? _pressed;

    public ShelfView(FileShelf shelf)
    {
        _shelf = shelf;
        InitializeComponent();
        ClearButton.Click += (_, _) => _shelf.Clear();
    }

    public void Show(IReadOnlyList<ShelfEntry> entries)
    {
        Entries.ItemsSource = entries;
        EmptyArea.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        FilledArea.Visibility = entries.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        CountText.Text = entries.Count == 1
            ? Strings.ShelfOneFile
            : string.Format(CultureInfo.InvariantCulture, Strings.ShelfManyFiles, entries.Count);
    }

    /// <summary>What other apps receive. The extra format tells the shelf not to take its own file back.</summary>
    internal static DataObject DataFor(string path)
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { path });
        data.SetData(FileDropTarget.OwnFormat, true);
        return data;
    }

    private static ShelfEntry EntryOf(object sender) => (ShelfEntry)((FrameworkElement)sender).DataContext;

    private void OnTilePressed(object sender, MouseButtonEventArgs e)
    {
        // A quick drag leaves the tile before the first move arrives, so follow the mouse everywhere.
        _pressed = (EntryOf(sender), e.GetPosition(this));
        ((UIElement)sender).CaptureMouse();
        e.Handled = true;
    }

    private void OnTileReleased(object sender, MouseButtonEventArgs e) => ((UIElement)sender).ReleaseMouseCapture();

    private void OnTileCaptureLost(object sender, MouseEventArgs e) => _pressed = null;

    private void OnTileDragged(object sender, MouseEventArgs e)
    {
        if (_pressed is not { } pressed || pressed.Entry.IsMissing)
        {
            return;
        }

        var distance = e.GetPosition(this) - pressed.Start;
        if (Math.Abs(distance.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(distance.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        // Without move, no app can take the original away.
        ((UIElement)sender).ReleaseMouseCapture();
        DragDrop.DoDragDrop(this, DataFor(pressed.Entry.Item.Path), DragDropEffects.Copy | DragDropEffects.Link);
    }

    private void OnRemoved(object sender, RoutedEventArgs e) => _shelf.Remove(EntryOf(sender).Item.Id);
}
