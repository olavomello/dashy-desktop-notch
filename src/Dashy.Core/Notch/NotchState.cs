namespace Dashy.Core.Notch;

public enum NotchState
{
    Rest,
    Activity,
    Open,
    Receiving,

    /// <summary>One module has the whole notch, larger than ever, until the user ends it.</summary>
    Presenting,

    /// <summary>Thin strip, while a maximized window is on the notch's monitor.</summary>
    Collapsed,

    /// <summary>Not visible, while a fullscreen window is on the notch's monitor.</summary>
    Hidden,
}
