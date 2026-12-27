using Dashy.Core.Focus;

namespace Dashy.Core.Tests.Focus;

public class TaskListTests
{
    private readonly TaskList _tasks = new(new TaskData());

    private string Texts => string.Join(",", _tasks.Data.Items.Select(t => t.Text));

    private Guid IdOf(string text) => _tasks.Data.Items.Single(t => t.Text == text).Id;

    [Fact]
    public void Adds_clean_text()
    {
        Assert.True(_tasks.Add("  comprar \n pão  "));
        Assert.False(_tasks.Add("   "));
        Assert.True(_tasks.Add(new string('a', 500)));

        Assert.Equal("comprar pão", _tasks.Data.Items[0].Text);
        Assert.Equal(TaskList.MaxTextLength, _tasks.Data.Items[1].Text.Length);
    }

    [Fact]
    public void Keeps_what_is_done_at_the_end()
    {
        _tasks.Add("a");
        _tasks.Add("b");
        _tasks.Add("c");
        _tasks.Toggle(IdOf("a"));
        Assert.Equal("b,c,a", Texts);

        _tasks.Add("d");
        Assert.Equal("b,c,d,a", Texts);

        _tasks.Toggle(IdOf("a"));
        Assert.All(_tasks.Data.Items, t => Assert.False(t.IsDone));
    }

    [Fact]
    public void Removes_one()
    {
        _tasks.Add("a");
        _tasks.Add("b");
        _tasks.Remove(IdOf("a"));
        _tasks.Toggle(Guid.NewGuid());

        Assert.Equal("b", Texts);
    }

    [Fact]
    public void Has_a_limit()
    {
        for (var i = 0; i < TaskList.MaxItems; i++)
        {
            Assert.True(_tasks.Add("x"));
        }

        Assert.False(_tasks.Add("x"));
    }

    [Fact]
    public void Drops_unusable_entries()
    {
        var item = new TaskItem(Guid.NewGuid(), "a", false);
        var data = new TaskData { Items = [item, item, null!, new(Guid.NewGuid(), null!, false)] };

        Assert.Equal([item], data.Sanitize().Items);
        Assert.Empty(new TaskData { Items = null! }.Sanitize().Items);
    }
}
