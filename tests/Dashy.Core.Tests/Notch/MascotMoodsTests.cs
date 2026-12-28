using Dashy.Core.Focus;
using Dashy.Core.Notch;

namespace Dashy.Core.Tests.Notch;

public sealed class MascotMoodsTests
{
    [Fact]
    public void Every_mood_moves() => Assert.All(Enum.GetValues<MascotMood>(), mood => Assert.Contains(MascotFilm.Of(mood), MascotFilm.All));

    [Fact]
    public void Is_neutral_when_nothing_happens() => Assert.Equal(MascotMood.Neutral, MascotMoods.Choose([]));

    [Theory]
    [InlineData(MascotMood.Music, MascotMood.Focused, MascotMood.FocusedWithMusic)]
    [InlineData(MascotMood.Music, MascotMood.Searching, MascotMood.Searching)]
    [InlineData(MascotMood.Music, MascotMood.Timer, MascotMood.Timer)]
    [InlineData(MascotMood.Music, MascotMood.Urgent, MascotMood.Urgent)]
    [InlineData(MascotMood.Focused, MascotMood.Alert, MascotMood.Alert)]
    [InlineData(MascotMood.Confused, MascotMood.Music, MascotMood.Music)]
    [InlineData(MascotMood.Exhausted, MascotMood.Thinking, MascotMood.Thinking)]
    [InlineData(MascotMood.Urgent, MascotMood.Listening, MascotMood.Listening)]
    public void Shows_what_matters_most(MascotMood one, MascotMood other, MascotMood expected) =>
        Assert.Equal(expected, MascotMoods.Choose([one, other]));

    [Theory]
    [InlineData(FocusPhase.Running, FocusKind.Focus, 600, MascotMood.Focused)]
    [InlineData(FocusPhase.Running, FocusKind.Focus, 60, MascotMood.Urgent)]
    [InlineData(FocusPhase.Running, FocusKind.Custom, 600, MascotMood.Timer)]
    [InlineData(FocusPhase.Running, FocusKind.Custom, 5, MascotMood.Urgent)]
    [InlineData(FocusPhase.Running, FocusKind.ShortBreak, 5, MascotMood.Sleeping)]
    [InlineData(FocusPhase.Finished, FocusKind.Focus, 0, MascotMood.Celebrating)]
    [InlineData(FocusPhase.Finished, FocusKind.ShortBreak, 0, MascotMood.Alert)]
    [InlineData(FocusPhase.Paused, FocusKind.Focus, 600, null)]
    public void Follows_the_timer(FocusPhase phase, FocusKind kind, int seconds, MascotMood? expected) =>
        Assert.Equal(expected, MascotMoods.Of(new FocusState { Phase = phase, Kind = kind }, TimeSpan.FromSeconds(seconds), openTasks: 0));

    [Theory]
    [InlineData(MascotMoods.ManyTasks - 1, null)]
    [InlineData(MascotMoods.ManyTasks, MascotMood.Exhausted)]
    public void Tires_of_many_tasks(int open, MascotMood? expected) =>
        Assert.Equal(expected, MascotMoods.Of(new FocusState(), TimeSpan.Zero, open));

    [Fact]
    public void Reacts_to_tasks()
    {
        var list = new TaskList(new TaskData());
        var reactions = new List<MascotMood?>();
        var before = list.Data;
        list.Changed += (_, _) => (_, before) = (Record(MascotMoods.Of(before, list.Data)), list.Data);

        list.Add("One");
        list.Toggle(list.Data.Items[0].Id);
        list.Toggle(list.Data.Items[0].Id);
        list.Remove(list.Data.Items[0].Id);

        Assert.Equal([MascotMood.Ready, MascotMood.Celebrating, null, null], reactions);

        bool Record(MascotMood? mood)
        {
            reactions.Add(mood);
            return true;
        }
    }
}
