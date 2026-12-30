using Dashy.Core.Prompter;

namespace Dashy.Core.Tests.Prompter;

public class ScriptTests
{
    [Fact]
    public void Splits_paragraphs_and_words()
    {
        var script = Script.Parse("Good morning,  everyone.\r\n\r\n A year\tago\n");

        Assert.Equal(["Good", "morning,", "everyone.", "A", "year", "ago"], script.Words.Select(w => w.Text));
        Assert.Equal([0, 0, 0, 1, 1, 1], script.Words.Select(w => w.Paragraph));
    }

    [Fact]
    public void Takes_longer_on_long_words_and_pauses_without_changing_the_pace()
    {
        var script = Script.Parse("so extraordinary so, so (so.) so");
        double Took(int word) => script.Words[word + 1].Start - script.Words[word].Start;

        Assert.True(Took(1) > Took(0));
        Assert.True(Took(2) > Took(3));
        Assert.True(Took(4) > Took(2));
        Assert.Equal(TimeSpan.FromMinutes(6 / 120.0), script.TimeAt(120));
    }

    [Fact]
    public void Finds_the_word_of_each_moment()
    {
        var script = Script.Parse("one two, three. four");

        for (var i = 0; i < script.Words.Count; i++)
        {
            Assert.Equal(i, script.WordAt(script.Words[i].Start + 0.001));
        }

        Assert.Equal((0, 3), (script.WordAt(-1), script.WordAt(99)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n\t\n")]
    public void An_empty_text_has_no_word(string text)
    {
        var script = Script.Parse(text);

        Assert.Equal((0, -1, TimeSpan.Zero), (script.Words.Count, script.WordAt(0), script.TimeAt(100)));
    }

    [Theory]
    [InlineData("\"")]
    [InlineData("''' … — -")]
    public void Marks_alone_are_words_too(string text) => Assert.NotEmpty(Script.Parse(text).Words);
}
