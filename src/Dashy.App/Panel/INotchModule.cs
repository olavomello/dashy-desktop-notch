using System.Windows;
using Dashy.Core.Notch;

namespace Dashy.App.Panel;

/// <summary>What fills the whole notch while the user reads from it.</summary>
/// <param name="IsPrivate">Kept out of shared screens and recordings.</param>
internal sealed record NotchStage(FrameworkElement View, Size Size, bool IsPrivate);

/// <summary>One module of the notch. Used from the UI thread only.</summary>
internal interface INotchModule : IDisposable
{
    ModuleKind Kind { get; }

    string Name { get; }

    /// <summary>Character of the Windows icon font.</summary>
    string Glyph { get; }

    /// <summary>Drawing used in place of the character. Null for modules that have none.</summary>
    FrameworkElement? Icon => null;

    /// <summary>What the open panel shows.</summary>
    FrameworkElement View { get; }

    /// <summary>What the closed notch shows during an activity. Null for modules that have none.</summary>
    FrameworkElement? ActivityView { get; }

    /// <summary>True when the activity needs the place of the clock.</summary>
    bool ActivityHidesClock => false;

    /// <summary>False hides the module, such as when no player is open.</summary>
    bool IsAvailable { get; }

    bool HasActivity { get; }

    /// <summary>True when the module cannot work on this computer.</summary>
    bool HasFailed { get; }

    /// <summary>The face this module asks of the mascot, for as long as it lasts.</summary>
    MascotMood? Mood => null;

    /// <summary>Not null while this module takes the whole notch, in front of any app.</summary>
    NotchStage? Stage => null;

    /// <summary>The user pressed the shortcut while this module had the whole notch.</summary>
    void PressShortcut()
    {
    }

    /// <summary>Raised when any of the properties above changes.</summary>
    event EventHandler? Changed;

    /// <summary>The user is needed now, so the notch opens by itself for as long as the activity lasts.</summary>
    event EventHandler? Called
    {
        add { }
        remove { }
    }

    /// <summary>The user got what they came for, so the keyboard goes back to the app they were using.</summary>
    event EventHandler? Finished
    {
        add { }
        remove { }
    }

    /// <summary>Something the mascot reacts to for a moment. Most modules have nothing like it.</summary>
    event EventHandler<MascotMood>? Reacted
    {
        add { }
        remove { }
    }
}
