using Dashy.Core.Platform;

namespace Dashy.Core.Notch;

public static class NotchStateResolver
{
    public static NotchState Resolve(NotchInputs inputs)
    {
        if (inputs.IsPresenting)
        {
            return NotchState.Presenting;
        }

        // Over a fullscreen app only the shortcut may bring the notch back, and typing keeps it there.
        if (inputs.Coverage == WindowCoverage.Fullscreen && !inputs.IsOpenedByShortcut && !inputs.IsEditing)
        {
            return NotchState.Hidden;
        }

        if (inputs.IsReceivingFile)
        {
            return NotchState.Receiving;
        }

        if (inputs.IsOpenedByPointer || inputs.IsOpenedByShortcut || inputs.IsEditing || inputs.IsAlerting)
        {
            return NotchState.Open;
        }

        if (inputs.Coverage == WindowCoverage.Maximized)
        {
            return NotchState.Collapsed;
        }

        return inputs.HasActivity ? NotchState.Activity : NotchState.Rest;
    }
}
