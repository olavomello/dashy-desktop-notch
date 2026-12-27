namespace Dashy.Core.Notch;

public enum NotchState
{
    Rest,
    Activity,
    Open,
    Receiving,

    /// <summary>Thin strip, while a maximized window is on the notch's monitor.</summary>
    Collapsed,

    /// <summary>Not visible, while a fullscreen window is on the notch's monitor.</summary>
    Hidden,
}
