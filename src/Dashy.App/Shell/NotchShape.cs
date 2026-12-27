using System.Windows;
using System.Windows.Media;

namespace Dashy.App.Shell;

/// <summary>
/// Outline of the notch. The top flares outward so it flows out of the screen edge,
/// and the bottom corners are soft continuous curves instead of circular arcs.
/// </summary>
internal static class NotchShape
{
    public const double MaxFlare = 12;
    private const double MaxBottomCurve = 30;
    private const double BottomCurveShare = 0.62;

    // How far each control point sits from the corner. Lower is a sharper corner.
    private const double FlareTension = 0.38;
    private const double BottomTension = 0.32;

    public static Geometry Create(double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            return Geometry.Empty;
        }

        var flare = Math.Min(MaxFlare, Math.Min(height / 2, width / 4));
        var curve = Math.Min(Math.Min(height * BottomCurveShare, MaxBottomCurve), Math.Min(height - flare, (width / 2) - flare));
        var left = flare;
        var right = width - flare;

        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(new Point(0, 0), isFilled: true, isClosed: true);
            Curve(path, new(flare * (1 - FlareTension), 0), new(left, flare * FlareTension), new(left, flare));
            path.LineTo(new Point(left, height - curve), isStroked: true, isSmoothJoin: true);
            Curve(path, new(left, height - (curve * BottomTension)), new(left + (curve * BottomTension), height), new(left + curve, height));
            path.LineTo(new Point(right - curve, height), isStroked: true, isSmoothJoin: true);
            Curve(path, new(right - (curve * BottomTension), height), new(right, height - (curve * BottomTension)), new(right, height - curve));
            path.LineTo(new Point(right, flare), isStroked: true, isSmoothJoin: true);
            Curve(path, new(right, flare * FlareTension), new(width - (flare * (1 - FlareTension)), 0), new(width, 0));
        }

        geometry.Freeze();
        return geometry;
    }

    private static void Curve(StreamGeometryContext path, Point control1, Point control2, Point end) =>
        path.BezierTo(control1, control2, end, isStroked: true, isSmoothJoin: true);
}
