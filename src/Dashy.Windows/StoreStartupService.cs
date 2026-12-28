using Dashy.Core.Platform;
using Windows.ApplicationModel;

namespace Dashy.Windows;

/// <summary>Starts the app with Windows when it came from the Store. There the Run key would only be seen by the app itself.</summary>
internal sealed class StoreStartupService : IStartupService
{
    /// <summary>The same as in scripts/installers/store/AppxManifest.xml.</summary>
    internal const string TaskId = "DashyStartup";

    public bool IsEnabled => Find().State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;

    /// <exception cref="StartupBlockedException">The user turned it off in Windows, so the app may not turn it on.</exception>
    public void SetEnabled(bool enabled)
    {
        var task = Find();
        if (!enabled)
        {
            task.Disable();
        }
        else if (Wait(() => task.RequestEnableAsync().AsTask()) is not (StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy))
        {
            throw new StartupBlockedException();
        }
    }

    private static StartupTask Find() => Wait(() => StartupTask.GetAsync(TaskId).AsTask());

    /// <summary>Windows answers at once. It runs elsewhere so that it never waits for the thread that waits here.</summary>
    private static T Wait<T>(Func<Task<T>> ask) => Task.Run(ask).GetAwaiter().GetResult();
}
