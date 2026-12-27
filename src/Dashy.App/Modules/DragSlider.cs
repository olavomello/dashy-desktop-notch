using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Dashy.App.Modules;

/// <summary>A slider that keeps following the mouse after a press anywhere on it, not only on the thumb.</summary>
internal sealed class DragSlider : Slider
{
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (GetTemplateChild("PART_Track") is Track { Thumb: { IsMouseCaptured: false, IsMouseOver: false } thumb })
        {
            UpdateLayout();
            thumb.RaiseEvent(new MouseButtonEventArgs(e.MouseDevice, e.Timestamp, MouseButton.Left) { RoutedEvent = MouseLeftButtonDownEvent });
            e.Handled = true;
        }
    }
}
