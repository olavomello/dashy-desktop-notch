using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace Dashy.App.Shell;

/// <summary>Notices files dragged over an element. It only takes references, so the source never moves its files.</summary>
internal sealed class FileDropTarget
{
    /// <summary>Marks files that come from the shelf itself, which it must not take back.</summary>
    public const string OwnFormat = "Dashy.Shelf";

    private readonly Dispatcher _dispatcher;
    private int _version;
    private bool _isOver;

    public FileDropTarget(UIElement element)
    {
        _dispatcher = element.Dispatcher;
        element.AllowDrop = true;
        // Files come before any field under them, which would refuse them. Text is still for the field.
        element.PreviewDragEnter += ForFiles(OnDragOver);
        element.PreviewDragOver += ForFiles(OnDragOver);
        element.PreviewDrop += ForFiles(OnDrop);
        element.DragEnter += OnDragOver;
        element.DragOver += OnDragOver;
        element.DragLeave += OnDragLeave;
        element.Drop += OnDrop;
    }

    public event EventHandler<bool>? DragChanged;

    public event EventHandler<IReadOnlyList<string>>? Dropped;

    /// <summary>Never a move: that would let the source delete the original.</summary>
    internal static DragDropEffects EffectFor(IDataObject data, DragDropEffects allowed)
    {
        if (!data.GetDataPresent(DataFormats.FileDrop) || data.GetDataPresent(OwnFormat))
        {
            return DragDropEffects.None;
        }

        return allowed.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : allowed & DragDropEffects.Copy;
    }

    private static DragEventHandler ForFiles(DragEventHandler handler) => (sender, e) =>
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            handler(sender, e);
        }
    };

    private void OnDragOver(object sender, DragEventArgs e)
    {
        _version++;
        e.Effects = EffectFor(e.Data, e.AllowedEffects);
        e.Handled = true;
        if (e.Effects != DragDropEffects.None)
        {
            SetOver(true);
        }
    }

    private void OnDragLeave(object sender, DragEventArgs e)
    {
        // Also raised when moving between inner elements, followed at once by an enter.
        var version = ++_version;
        _dispatcher.BeginInvoke(() =>
        {
            if (version == _version)
            {
                SetOver(false);
            }
        });
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        _version++;
        e.Effects = EffectFor(e.Data, e.AllowedEffects);
        e.Handled = true;
        var paths = e.Effects == DragDropEffects.None ? null : ReadPaths(e.Data);
        if (paths is null)
        {
            SetOver(false);
            return;
        }

        _isOver = false;
        Dropped?.Invoke(this, paths);
    }

    /// <summary>The data belongs to another app, which may fail to deliver it.</summary>
    private static string[]? ReadPaths(IDataObject data)
    {
        try
        {
            return data.GetData(DataFormats.FileDrop) as string[];
        }
        catch (Exception e) when (e is COMException or OutOfMemoryException)
        {
            return null;
        }
    }

    private void SetOver(bool isOver)
    {
        if (isOver != _isOver)
        {
            _isOver = isOver;
            DragChanged?.Invoke(this, isOver);
        }
    }
}
