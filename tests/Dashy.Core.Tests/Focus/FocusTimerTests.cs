using Dashy.Core.Focus;
using Dashy.Core.Storage;

namespace Dashy.Core.Tests.Focus;

public sealed class FocusTimerTests
{
    private const int Minute = 60_000;
    private readonly ManualTime _time = new();
    private readonly FocusTimer _timer;

    public FocusTimerTests() => _timer = new FocusTimer(_time, new FocusState());

    private void Complete(FocusKind kind)
    {
        _timer.Start(kind);
        _time.Advance((int)FocusTimer.DurationOf(kind).TotalMilliseconds);
        _timer.Refresh();
    }

    [Fact]
    public void Runs_until_its_end_time()
    {
        var finished = 0;
        _timer.Finished += (_, _) => finished++;
        _timer.Start(FocusKind.Focus);

        _time.Advance(24 * Minute);
        _timer.Refresh();
        Assert.Equal(FocusPhase.Running, _timer.State.Phase);
        Assert.Equal(TimeSpan.FromMinutes(1), _timer.Remaining);

        _time.Advance(Minute);
        _timer.Refresh();
        _timer.Refresh();
        Assert.Equal(FocusPhase.Finished, _timer.State.Phase);
        Assert.Equal(1, finished);
    }

    [Fact]
    public void A_pause_does_not_consume_time()
    {
        _timer.StartCustom(TimeSpan.FromMinutes(10));
        _time.Advance(4 * Minute);
        _timer.Pause();
        _time.Advance(60 * Minute);
        _timer.Refresh();
        Assert.Equal(TimeSpan.FromMinutes(6), _timer.Remaining);

        _timer.Resume();
        _time.Advance(5 * Minute);
        Assert.Equal(TimeSpan.FromMinutes(1), _timer.Remaining);
    }

    [Fact]
    public void Offers_a_long_break_after_four_focus_periods()
    {
        for (var i = 0; i < 3; i++)
        {
            Complete(FocusKind.Focus);
            Assert.Equal(FocusKind.ShortBreak, _timer.Next);
            Complete(FocusKind.ShortBreak);
            Assert.Equal(FocusKind.Focus, _timer.Next);
        }

        Complete(FocusKind.Focus);
        Assert.Equal(FocusKind.LongBreak, _timer.Next);

        Complete(FocusKind.LongBreak);
        Complete(FocusKind.Focus);
        Assert.Equal(FocusKind.ShortBreak, _timer.Next);
    }

    [Fact]
    public void Ending_while_the_app_was_closed_shows_as_finished()
    {
        _timer.Start(FocusKind.Focus);
        var saved = _timer.State;
        _time.Advance(300 * Minute);

        var reopened = new FocusTimer(_time, saved);

        Assert.Equal(FocusPhase.Finished, reopened.State.Phase);
        Assert.Equal(1, reopened.State.CompletedFocus);
    }

    [Fact]
    public void Clearing_stops_it()
    {
        _timer.Start(FocusKind.Focus);
        _timer.Clear();
        _time.Advance(30 * Minute);
        _timer.Refresh();

        Assert.Equal(FocusPhase.Idle, _timer.State.Phase);
        Assert.Equal(TimeSpan.Zero, _timer.Remaining);
    }

    [Fact]
    public void Survives_being_saved_and_loaded()
    {
        var folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
        try
        {
            var store = new JsonStore<FocusState>(Path.Combine(folder, "timer.json"), _time, s => s.Sanitize());
            _timer.Start(FocusKind.ShortBreak);
            store.Save(_timer.State);

            Assert.Equal(_timer.State, store.Load().Value);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(60 * 24)]
    public void Discards_an_impossible_duration(int minutes)
    {
        var state = new FocusState { Phase = FocusPhase.Running, Duration = TimeSpan.FromMinutes(minutes) };

        Assert.Equal(FocusPhase.Idle, state.Sanitize().Phase);
    }

    [Fact]
    public void Refuses_a_custom_timer_out_of_range()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _timer.StartCustom(TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => _timer.StartCustom(TimeSpan.FromDays(1)));
    }
}
