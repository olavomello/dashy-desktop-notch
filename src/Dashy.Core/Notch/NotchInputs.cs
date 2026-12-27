using Dashy.Core.Platform;

namespace Dashy.Core.Notch;

/// <summary>Everything the notch state depends on.</summary>
public sealed record NotchInputs
{
    public bool IsOpenedByPointer { get; init; }

    public bool IsOpenedByShortcut { get; init; }

    public bool IsReceivingFile { get; init; }

    public bool HasActivity { get; init; }

    public WindowCoverage Coverage { get; init; }
}
