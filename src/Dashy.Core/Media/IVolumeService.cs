namespace Dashy.Core.Media;

/// <param name="Level">From 0 to 1.</param>
/// <param name="IsWholeComputer">True when Windows does not tell which sound is the player's, so this is the volume of everything.</param>
public sealed record VolumeState(double Level, bool IsMuted, bool IsWholeComputer);

/// <summary>Volume of a player, apart from the other apps. It may take a moment, so keep it away from the UI thread.</summary>
public interface IVolumeService
{
    /// <summary>Null when the computer has nowhere to play sound.</summary>
    /// <param name="source">The player, as in <see cref="MediaSnapshot.Source"/>.</param>
    VolumeState? Read(string source);

    void Change(string source, double level, bool isMuted);
}
