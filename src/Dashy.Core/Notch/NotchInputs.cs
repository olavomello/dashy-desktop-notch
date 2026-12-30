using Dashy.Core.Platform;

namespace Dashy.Core.Notch;

/// <summary>Everything the notch state depends on.</summary>
public sealed record NotchInputs
{
    public bool IsOpenedByPointer { get; init; }

    public bool IsOpenedByShortcut { get; init; }

    /// <summary>Something needs an answer, so the notch opened by itself.</summary>
    public bool IsAlerting { get; init; }

    /// <summary>The user is typing in the notch, so it must not close under the text.</summary>
    public bool IsEditing { get; init; }

    /// <summary>The user is reading from the notch, in front of any app.</summary>
    public bool IsPresenting { get; init; }

    public bool IsReceivingFile { get; init; }

    public bool HasActivity { get; init; }

    public WindowCoverage Coverage { get; init; }
}
