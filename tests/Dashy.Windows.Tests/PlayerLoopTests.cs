using System.Runtime.InteropServices;

namespace Dashy.Windows.Tests;

public class PlayerLoopTests
{
    private static readonly TimeSpan Soon = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    public static TheoryData<Exception> PassingFailures =>
    [
        new COMException(),
        new InvalidOperationException(),
        new NullReferenceException(), // What an empty answer from Windows (E_POINTER) becomes.
    ];

    [Theory]
    [MemberData(nameof(PassingFailures))]
    public async Task Reads_again_by_itself_after_a_passing_failure(Exception failure)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var recovered = new TaskCompletionSource();
        var (reads, losses) = (0, 0);
        var loop = new PlayerLoop(
            () =>
            {
                if (++reads == 1)
                {
                    throw failure;
                }

                recovered.TrySetResult();
                return Task.CompletedTask;
            },
            () => losses++,
            Soon);

        loop.Signal();
        var run = loop.RunAsync(stop.Token);
        await (await Task.WhenAny(recovered.Task, run)).WaitAsync(Patience, stop.Token);

        Assert.Equal(1, losses);
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task Any_other_failure_is_not_hidden()
    {
        var loop = new PlayerLoop(() => throw new NotSupportedException(), () => { }, Soon);

        loop.Signal();

        await Assert.ThrowsAsync<NotSupportedException>(
            () => loop.RunAsync(TestContext.Current.CancellationToken).WaitAsync(Patience, TestContext.Current.CancellationToken));
    }
}
