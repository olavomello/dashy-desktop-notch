using Dashy.Core.Media;

namespace Dashy.Core.Tests.Media;

public sealed class SteadyMediaServiceTests : IDisposable
{
    private readonly ManualTime _time = new();
    private readonly FakeMedia _media = new();
    private readonly SteadyMediaService _steady;
    private int _changes;

    public SteadyMediaServiceTests()
    {
        _steady = new SteadyMediaService(_media, _time);
        _steady.Changed += (_, _) => _changes++;
        _media.Report(new MediaSnapshot { Title = "a" });
        _changes = 0;
    }

    public void Dispose() => _steady.Dispose();

    [Fact]
    public void Music_stays_during_the_gap_between_tracks()
    {
        _media.Report(null);
        _time.Advance(1900);
        Assert.Equal("a", _steady.Current?.Title);
        Assert.Equal(0, _changes);

        _media.Report(new MediaSnapshot { Title = "b" });
        _time.Advance(5000);
        Assert.Equal("b", _steady.Current?.Title);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void Music_goes_when_the_player_is_really_gone()
    {
        _media.Report(null);
        _time.Advance(1000);
        _media.Report(null);
        _time.Advance(1000);

        Assert.Null(_steady.Current);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void A_failure_is_not_hidden()
    {
        _media.Failure = new InvalidOperationException();
        _media.Report(null);

        Assert.Null(_steady.Current);
        Assert.Same(_media.Failure, _steady.Failure);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task Commands_reach_the_player()
    {
        await _steady.SendAsync(MediaCommand.Next);

        Assert.Equal(MediaCommand.Next, _media.Sent);
    }

    [Fact]
    public void Disposing_ends_everything()
    {
        _media.Report(null);
        _steady.Dispose();
        _time.Advance(5000);

        Assert.True(_media.IsDisposed);
        Assert.Equal(0, _changes);
    }

    private sealed class FakeMedia : IMediaService
    {
        public event EventHandler? Changed;

        public MediaSnapshot? Current { get; private set; }

        public Exception? Failure { get; set; }

        public MediaCommand? Sent { get; private set; }

        public bool IsDisposed { get; private set; }

        public void Report(MediaSnapshot? snapshot)
        {
            Current = snapshot;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public Task SendAsync(MediaCommand command)
        {
            Sent = command;
            return Task.CompletedTask;
        }

        public void Dispose() => IsDisposed = true;
    }
}
