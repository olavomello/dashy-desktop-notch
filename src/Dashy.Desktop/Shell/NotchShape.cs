using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Dashy.Desktop.Shell;

/// <summary>The outline of the notch, with the same curves as on Windows: the top flows out of the edge of the screen.</summary>
internal static class NotchShape
{
    private const double MaxFlare = 12;
    private const double MaxBottomCurve = 30;
    private const double BottomCurveShare = 0.62;

    // How far each control point sits from the corner. Lower is a sharper corner.
    private const double FlareTension = 0.38;
    private const double BottomTension = 0.32;

    public static Geometry Create(double width, double height)
    {
        var geometry = new StreamGeometry();
        if (width <= 0 || height <= 0)
        {
            return geometry;
        }

        var left = Math.Min(MaxFlare, Math.Min(height / 2, width / 4));
        var curve = Math.Min(Math.Min(height * BottomCurveShare, MaxBottomCurve), Math.Min(height - left, (width / 2) - left));
        var right = width - left;
        var (flare, bottom) = (left * FlareTension, curve * BottomTension);

        using var path = geometry.Open();
        path.BeginFigure(new Point(0, 0), isFilled: true);
        path.CubicBezierTo(new(left - flare, 0), new(left, flare), new(left, left));
        path.LineTo(new(left, height - curve));
        path.CubicBezierTo(new(left, height - bottom), new(left + bottom, height), new(left + curve, height));
        path.LineTo(new(right - curve, height));
        path.CubicBezierTo(new(right - bottom, height), new(right, height - bottom), new(right, height - curve));
        path.LineTo(new(right, left));
        path.CubicBezierTo(new(right, flare), new(right + flare, 0), new(width, 0));
        path.EndFigure(isClosed: true);
        return geometry;
    }
}

/// <summary>Draws the outline and keeps the content, and the clickable area, inside it.</summary>
internal sealed class NotchBody : Decorator
{
    public static readonly StyledProperty<IBrush?> BackgroundProperty = Border.BackgroundProperty.AddOwner<NotchBody>();

    static NotchBody() => AffectsRender<NotchBody>(BackgroundProperty);

    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Clip is { } outline)
        {
            context.DrawGeometry(Background, null, outline);
        }
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Clip = NotchShape.Create(finalSize.Width, finalSize.Height);
        return base.ArrangeOverride(finalSize);
    }
}
