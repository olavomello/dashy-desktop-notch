using Dashy.Core.Clips;

namespace Dashy.Core.Tests.Clips;

public class ClipHistoryTests
{
    private readonly ClipHistory _history = new([]);
    private int _minute;

    [Fact]
    public void Puts_the_newest_first()
    {
        Copy("a");
        var b = Copy("b");

        Assert.Equal(["b", "a"], Texts());
        Assert.Equal(b, _history.CurrentId);
    }

    [Fact]
    public void Brings_back_what_was_copied_again()
    {
        var a = Copy("a");
        _history.TogglePin(a);
        Copy("b");
        Copy("a");

        Assert.Equal(["a", "b"], Texts());
        Assert.Equal(a, _history.CurrentId);
        Assert.True(_history.Items[0].IsPinned);
    }

    [Fact]
    public void Keeps_pinned_ones_in_front_and_when_cleared()
    {
        var a = Copy("a");
        Copy("b");
        _history.TogglePin(a);
        Assert.Equal(["a", "b"], Texts());

        _history.Clear();
        Assert.Equal(["a"], Texts());

        _history.TogglePin(a);
        _history.Remove(a);
        _history.TogglePin(a);
        Assert.Empty(_history.Items);
    }

    [Fact]
    public void Drops_the_oldest_beyond_the_limit_but_never_a_pinned_one()
    {
        _history.TogglePin(Copy("first"));
        for (var i = 0; i < ClipHistory.MaxItems; i++)
        {
            Copy($"n{i}");
        }

        Assert.Equal(ClipHistory.MaxItems, _history.Items.Count);
        Assert.Equal("first", _history.Items[0].Text);
        Assert.DoesNotContain("n0", Texts());
    }

    [Fact]
    public void Drops_old_images_when_they_take_too_much_memory()
    {
        CopyImage(1);
        CopyImage(2);
        CopyImage(3);

        Assert.Equal(2, _history.Items.Count);
        Assert.Equal(3, _history.Items[0].Image.Span[0]);
    }

    [Fact]
    public void Marks_what_is_on_the_clipboard_without_moving_it()
    {
        var a = Copy("a");
        Copy("b");
        var raised = 0;
        _history.Changed += (_, _) => raised++;

        _history.SetCurrent(a);
        _history.SetCurrent(a);

        Assert.Equal(a, _history.CurrentId);
        Assert.Equal(["b", "a"], Texts());
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Finds_by_words_and_kind()
    {
        Copy("Reunião de Março");
        Copy("https://example.com/marco");
        CopyImage(1);

        Assert.Equal(["Reunião de Março"], _history.Find("marco reuniao", null).Select(c => c.Text));
        Assert.Equal(2, _history.Find("marco", null).Count);
        Assert.Single(_history.Find("marco", ClipKind.Link));
        Assert.Single(_history.Find(" ", ClipKind.Image));
        Assert.Equal(3, _history.Find("", null).Count);
    }

    private IEnumerable<string> Texts() => _history.Items.Select(i => i.Text);

    private Guid Copy(string text)
    {
        _history.Add(Clip.FromText(text, Next()));
        return _history.CurrentId!.Value;
    }

    private void CopyImage(byte first)
    {
        var png = new byte[(int)(ClipHistory.MaxBytes / 5 * 2)];
        png[0] = first;
        _history.Add(Clip.FromImage(png, Next()));
    }

    private DateTimeOffset Next() => DateTimeOffset.UnixEpoch.AddMinutes(_minute++);
}
