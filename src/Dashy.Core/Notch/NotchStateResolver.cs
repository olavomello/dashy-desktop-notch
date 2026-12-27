using Dashy.Core.Platform;

namespace Dashy.Core.Notch;

public static class NotchStateResolver
{
    public static NotchState Resolve(NotchInputs inputs)
    {
        // Over a fullscreen app only the shortcut may bring the notch back.
        if (inputs.Coverage == WindowCoverage.Fullscreen && !inputs.IsOpenedByShortcut)
        {
            return NotchState.Hidden;
        }

        if (inputs.IsReceivingFile)
        {
            return NotchState.Receiving;
        }

        if (inputs.IsOpenedByPointer || inputs.IsOpenedByShortcut)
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
