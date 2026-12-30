using Avalonia;
using Dashy.Core.Notch;
using Dashy.Core.Platform;

namespace Dashy.Desktop.Shell;

/// <summary>Size and place of the notch in each state, at 100% scaling. Other apps never shrink it here.</summary>
internal static class NotchLayout
{
    /// <summary>What a stage may need, with its largest text and most lines.</summary>
    public static readonly Size Largest = new(800, 420);

    public static Size SizeOf(NotchState state) => state switch
    {
        NotchState.Rest => new(144, 32),
        NotchState.Activity => new(264, 32),
        NotchState.Open or NotchState.Receiving => new(624, 200),
        NotchState.Presenting => Largest,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    public static bool IsOpen(NotchState state) => state is NotchState.Open or NotchState.Receiving;

    public static bool IsClosed(NotchState state) => state is NotchState.Rest or NotchState.Activity;

    /// <summary>Where the window goes, in the pixels of the desktop.</summary>
    public static PixelPoint PlaceOf(MonitorInfo monitor, Size size, double position)
    {
        var place = NotchPlacement.Place(
            monitor.WorkArea, (int)Math.Ceiling(size.Width * monitor.Scale), (int)Math.Ceiling(size.Height * monitor.Scale), position);
        return new PixelPoint(place.X, place.Y);
    }
}
