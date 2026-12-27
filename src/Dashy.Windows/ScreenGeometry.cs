using Dashy.Core.Platform;

namespace Dashy.Windows;

internal static class ScreenGeometry
{
    /// <summary>Thinner leftovers come from rounding between neighbouring windows, not from something visible.</summary>
    private const int MinimumVisiblePixels = 3;

    public static bool Contains(ScreenRect outer, ScreenRect inner) =>
        outer.X <= inner.X && outer.Y <= inner.Y && Right(outer) >= Right(inner) && Bottom(outer) >= Bottom(inner);

    public static ScreenRect Intersect(ScreenRect first, ScreenRect second)
    {
        var x = Math.Max(first.X, second.X);
        var y = Math.Max(first.Y, second.Y);
        var width = Math.Min(Right(first), Right(second)) - x;
        var height = Math.Min(Bottom(first), Bottom(second)) - y;
        return width > 0 && height > 0 ? new ScreenRect(x, y, width, height) : default;
    }

    public static long Area(ScreenRect rect) => (long)rect.Width * rect.Height;

    /// <summary>Whether some of <paramref name="area"/> remains after all the covers are taken away together.</summary>
    public static bool HasVisiblePart(ScreenRect area, IEnumerable<ScreenRect> covers)
    {
        List<ScreenRect> visible = IsNoticeable(area) ? [area] : [];
        foreach (var cover in covers)
        {
            if (visible.Count == 0)
            {
                break;
            }

            visible = [.. visible.SelectMany(part => Subtract(part, cover)).Where(IsNoticeable)];
        }

        return visible.Count > 0;
    }

    private static IEnumerable<ScreenRect> Subtract(ScreenRect part, ScreenRect cover)
    {
        var hole = Intersect(part, cover);
        if (hole == default)
        {
            return [part];
        }

        return
        [
            new(part.X, part.Y, part.Width, hole.Y - part.Y),
            new(part.X, Bottom(hole), part.Width, Bottom(part) - Bottom(hole)),
            new(part.X, hole.Y, hole.X - part.X, hole.Height),
            new(Right(hole), hole.Y, Right(part) - Right(hole), hole.Height),
        ];
    }

    private static bool IsNoticeable(ScreenRect rect) =>
        rect.Width >= MinimumVisiblePixels && rect.Height >= MinimumVisiblePixels;

    private static int Right(ScreenRect rect) => rect.X + rect.Width;

    private static int Bottom(ScreenRect rect) => rect.Y + rect.Height;
}
