using Dashy.Core.Notch;

namespace Dashy.Core.Tests.Notch;

public sealed class MascotLifeTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly ManualTime _time = new();
    private readonly MascotLife _life;

    public MascotLifeTests() => _life = new MascotLife(_time, new Random(1));

    [Fact]
    public void Plays_along_when_the_pointer_comes_and_then_goes_back()
    {
        _life.Touch();

        Assert.Contains(_life.Look(), MascotLife.Playful);
        Assert.Equal(MascotLife.ReactionTime, _life.NextChange);
        _time.Advance(MascotLife.ReactionTime);
        Assert.Equal(MascotMood.Neutral, _life.Look());
    }

    [Fact]
    public void Never_plays_the_same_way_twice_in_a_row()
    {
        var seen = new List<MascotMood>();
        for (var i = 0; i < 50; i++)
        {
            _life.Touch();
            seen.Add(_life.Look());
            _time.Advance(MascotLife.PokeTime + Second);
        }

        Assert.DoesNotContain(seen.Zip(seen.Skip(1)), pair => pair.First == pair.Second);
        Assert.Equal(MascotLife.Playful.Order(), seen.Distinct().Order());
    }

    [Fact]
    public void Gets_angry_when_poked()
    {
        Poke(MascotLife.Pokes - 1);
        Assert.NotEqual(MascotMood.Angry, _life.Look());

        Poke(1);
        Assert.Equal(MascotMood.Angry, _life.Look());
        _time.Advance(MascotLife.AngerTime);
        Assert.Equal(MascotMood.Neutral, _life.Look());
    }

    [Fact]
    public void Stays_angry_while_it_is_still_touched()
    {
        Poke(MascotLife.Pokes);
        _time.Advance(MascotLife.AngerTime - Second);
        _life.Touch();
        _time.Advance(MascotLife.AngerTime - Second);

        Assert.Equal(MascotMood.Angry, _life.Look());
    }

    [Fact]
    public void Slow_visits_are_not_pokes()
    {
        for (var i = 0; i < 10; i++)
        {
            _life.Touch();
            Assert.NotEqual(MascotMood.Angry, _life.Look());
            _time.Advance(MascotLife.PokeTime);
        }
    }

    [Fact]
    public void Gets_bored_after_a_while_and_changes_its_face()
    {
        Assert.Equal(MascotLife.BoredAfter, _life.NextChange);
        _time.Advance(MascotLife.BoredAfter - Second);
        Assert.Equal(MascotMood.Neutral, _life.Look());

        _time.Advance(Second);
        var last = MascotMood.Neutral;
        for (var i = 0; i < 20; i++)
        {
            var face = _life.Look();
            Assert.Contains(face, MascotLife.Bored);
            Assert.NotEqual(last, face);
            Assert.Equal(MascotLife.BoredFaceTime, _life.NextChange);
            last = face;
            _time.Advance(MascotLife.BoredFaceTime);
        }
    }

    [Fact]
    public void Wakes_up_when_the_user_does_something()
    {
        _time.Advance(MascotLife.BoredAfter);
        Assert.Contains(_life.Look(), MascotLife.Bored);

        _life.Act();

        Assert.Equal(MascotMood.Neutral, _life.Look());
        Assert.Equal(MascotLife.BoredAfter, _life.NextChange);
    }

    [Fact]
    public void Is_not_bored_while_something_goes_on()
    {
        _life.Show(MascotMood.Music);
        _time.Advance(10 * MascotLife.BoredAfter);
        Assert.Equal(MascotMood.Music, _life.Look());
        Assert.Null(_life.NextChange);

        // It only starts to wait when the music stops.
        _life.Show(MascotMood.Neutral);
        Assert.Equal(MascotMood.Neutral, _life.Look());
    }

    [Fact]
    public void Shows_what_is_going_on_again_after_a_reaction()
    {
        _life.Show(MascotMood.Focused);
        _life.React(MascotMood.Action);
        _life.Touch();
        Assert.Equal(MascotMood.Action, _life.Look());

        _time.Advance(MascotLife.ReactionTime);
        Assert.Equal(MascotMood.Focused, _life.Look());
    }

    [Fact]
    public void Finds_the_frames_of_a_film()
    {
        var film = MascotFilm.Transition;

        Assert.Equal((0, 0), film.PlaceOf(0));
        Assert.Equal((film.FrameWidth, film.FrameHeight), film.PlaceOf(film.Columns + 1));
    }

    private void Poke(int times)
    {
        for (var i = 0; i < times; i++)
        {
            _life.Touch();
            _time.Advance(0.5 * Second);
        }
    }
}
