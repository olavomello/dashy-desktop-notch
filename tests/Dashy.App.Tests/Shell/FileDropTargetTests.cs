using System.Windows;
using Dashy.App.Modules;
using Dashy.App.Shell;

namespace Dashy.App.Tests.Shell;

public class FileDropTargetTests
{
    private const DragDropEffects Everything = DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link;

    [Theory]
    [InlineData(Everything, DragDropEffects.Link)]
    [InlineData(DragDropEffects.Copy | DragDropEffects.Move, DragDropEffects.Copy)]
    [InlineData(DragDropEffects.Move, DragDropEffects.None)]
    public void Never_accepts_a_move(DragDropEffects allowed, DragDropEffects expected)
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { @"C:\a.txt" });

        Assert.Equal(expected, FileDropTarget.EffectFor(data, allowed));
    }

    [Fact]
    public void Ignores_text_and_its_own_files()
    {
        Assert.Equal(DragDropEffects.None, FileDropTarget.EffectFor(new DataObject("text"), Everything));
        Assert.Equal(DragDropEffects.None, FileDropTarget.EffectFor(ShelfView.DataFor(@"C:\a.txt"), Everything));
    }
}
