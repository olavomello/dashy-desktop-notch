using Dashy.Core.Platform;

namespace Dashy.Windows.AppWindows;

/// <summary>A window of another app that the user can see.</summary>
/// <param name="Bounds">Visible frame in physical pixels, without the invisible resize borders.</param>
/// <param name="HidesWhatIsBehind">False for windows that may be see-through.</param>
internal sealed record TopLevelWindow(
    nint Handle, ScreenRect Bounds, bool IsMaximized, bool HasCaption, bool HidesWhatIsBehind);

/// <summary>What is known about a window before deciding whether it matters.</summary>
/// <param name="Alpha">Opacity of the whole window, or null when Windows does not know it.</param>
internal sealed record WindowTraits(
    string ClassName, uint ExtendedStyle, bool IsVisible, bool IsMinimized, bool IsCloaked, bool IsOwnProcess,
    byte? Alpha);
