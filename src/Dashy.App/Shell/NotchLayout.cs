using System.Windows;
using Dashy.Core.Notch;

namespace Dashy.App.Shell;

/// <summary>Size of the notch in each state, flare included, at 100% scaling.</summary>
internal static class NotchLayout
{
    /// <summary>What the window has room for: a stage with its largest text and most lines.</summary>
    public static readonly Size Largest = new(800, 420);

    public static Size SizeOf(NotchState state) => state switch
    {
        NotchState.Rest => new(144, 32),
        NotchState.Activity => new(264, 32),
        NotchState.Open or NotchState.Receiving => new(664, 200),
        NotchState.Presenting => Largest,
        NotchState.Collapsed => new(120, 4),
        NotchState.Hidden => new(120, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    public static bool IsPanelVisible(NotchState state) => state is NotchState.Open or NotchState.Receiving;

    public static bool IsClockVisible(NotchState state) => state is NotchState.Rest or NotchState.Activity;
}
