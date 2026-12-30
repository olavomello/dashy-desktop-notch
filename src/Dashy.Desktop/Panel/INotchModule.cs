using Avalonia;
using Avalonia.Controls;
using Dashy.Core.Notch;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Panel;

/// <summary>What fills the whole notch while the user reads from it.</summary>
/// <param name="IsPrivate">Kept out of shared screens and recordings, where the system can do it.</param>
internal sealed record NotchStage(Control View, Size Size, bool IsPrivate);

/// <summary>One module of the notch. Used from the UI thread only.</summary>
internal interface INotchModule : IDisposable
{
    ModuleKind Kind { get; }

    string Name { get; }

    IconKind Icon { get; }

    /// <summary>What the open panel shows.</summary>
    Control View { get; }

    /// <summary>What the closed notch shows during an activity. Null for modules that have none.</summary>
    ActivityView? Activity => null;

    bool HasActivity => false;

    /// <summary>The face this module asks of the mascot, for as long as it lasts.</summary>
    MascotMood? Mood => null;

    /// <summary>Not null while this module takes the whole notch.</summary>
    NotchStage? Stage => null;

    /// <summary>Raised when any of the properties above changes.</summary>
    event EventHandler? Changed;

    /// <summary>The user is needed now, so the notch opens on this module.</summary>
    event EventHandler? Called
    {
        add { }
        remove { }
    }

    /// <summary>Something the mascot reacts to for a moment.</summary>
    event EventHandler<MascotMood>? Reacted;
}
