using Dashy.Core.Notch;

namespace Dashy.Core.Tests.Notch;

public class HoverIntentTests
{
    /// <summary>Holds posted work, like a busy interface thread.</summary>
    private sealed class QueueContext : SynchronizationContext
    {
        private readonly Queue<Action> _work = new();

        public override void Post(SendOrPostCallback d, object? state) => _work.Enqueue(() => d(state));

        public void Run()
        {
            while (_work.TryDequeue(out var action))
            {
                action();
            }
        }
    }

    [Fact]
    public void A_cancelled_timer_that_already_fired_does_not_open()
    {
        var context = new QueueContext();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            var time = new ManualTime();
            using var hover = new HoverIntent(time);
            hover.PointerEntered();
            time.Advance(150);

            hover.PointerLeft();
            context.Run();

            Assert.False(hover.IsActive);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }
}
