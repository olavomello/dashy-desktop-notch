using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Dashy.App.Shell;

/// <summary>Draws the notch outline and keeps its content, and the clickable area, inside it.</summary>
internal sealed class NotchBody : Decorator
{
    public static readonly DependencyProperty BackgroundProperty = Control.BackgroundProperty.AddOwner(
        typeof(NotchBody), new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    private Geometry _outline = Geometry.Empty;

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        _outline = NotchShape.Create(arrangeSize.Width, arrangeSize.Height);
        return base.ArrangeOverride(arrangeSize);
    }

    protected override Geometry GetLayoutClip(Size layoutSlotSize) => _outline;

    protected override void OnRender(DrawingContext drawingContext) =>
        drawingContext.DrawGeometry(Background, null, _outline);
}
