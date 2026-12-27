using System.Runtime.InteropServices;
using System.Threading.Channels;

namespace Dashy.Windows;

/// <summary>Runs one reading of the player at a time, when asked to, and tries again by itself when the player was not ready.</summary>
/// <param name="read">Reads the player.</param>
/// <param name="onLost">The reading failed because the player closed or changed meanwhile.</param>
/// <param name="retryAfter">Shorter than the gap the screen hides, so a passing failure is not seen.</param>
internal sealed class PlayerLoop(Func<Task> read, Action onLost, TimeSpan retryAfter)
{
    private readonly Channel<bool> _signals = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    /// <summary>The player can close between any two calls. Windows may then answer with nothing, which arrives as a null reference.</summary>
    public static bool IsPlayerGone(Exception e) =>
        e is COMException or InvalidOperationException or IOException or UnauthorizedAccessException or NullReferenceException;

    public void Signal() => _signals.Writer.TryWrite(true);

    /// <summary>Ends only when cancelled, or on a failure that is not the player's.</summary>
    public async Task RunAsync(CancellationToken stop)
    {
        await foreach (var _ in _signals.Reader.ReadAllAsync(stop))
        {
            try
            {
                await read();
            }
            catch (Exception e) when (IsPlayerGone(e))
            {
                onLost();
                await Task.Delay(retryAfter, stop);
                Signal();
            }
        }
    }
}
