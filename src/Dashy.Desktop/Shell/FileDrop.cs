using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Dashy.Desktop.Shell;

/// <summary>Receives files dragged from other apps. They are never moved, only referred to.</summary>
internal sealed class FileDrop
{
    /// <summary>Set while a file of the shelf itself is dragged, so the shelf does not take it back.</summary>
    public static bool IsOwnDrag { get; set; }

    // Going from one element to the next also raises a leave, so wait to see if the drag is still here.
    private readonly DispatcherTimer _leave = new() { Interval = TimeSpan.FromMilliseconds(120) };

    public FileDrop(Interactive area)
    {
        _leave.Tick += (_, _) => End();
        DragDrop.AddDragOverHandler(area, OnOver);
        DragDrop.AddDragLeaveHandler(area, (_, _) => _leave.Start());
        DragDrop.AddDropHandler(area, OnDropped);
    }

    public event EventHandler<bool>? DragChanged;

    public event EventHandler<IReadOnlyList<string>>? Dropped;

    private void OnOver(object? sender, DragEventArgs e)
    {
        _leave.Stop();
        var isWelcome = !IsOwnDrag && e.DataTransfer.Contains(DataFormat.File);
        e.DragEffects = isWelcome ? e.DragEffects & (DragDropEffects.Copy | DragDropEffects.Link) : DragDropEffects.None;
        if (isWelcome)
        {
            DragChanged?.Invoke(this, true);
        }
    }

    private void OnDropped(object? sender, DragEventArgs e)
    {
        End();
        var paths = IsOwnDrag ? [] : (e.DataTransfer.TryGetFiles() ?? []).Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (paths.Count > 0)
        {
            Dropped?.Invoke(this, paths);
        }
    }

    private void End()
    {
        _leave.Stop();
        DragChanged?.Invoke(this, false);
    }
}
