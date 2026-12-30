using Dashy.Core.Prompter;

namespace Dashy.Core.Tests.Prompter;

public class RichTextTests
{
    [Theory]
    [InlineData(@"{\rtf1\ansi Good \b morning\b0 .}", "Good morning.")]
    [InlineData(@"{\rtf1\ansi{\fonttbl{\f0 Arial;}}{\colortbl;\red0;}{\*\generator Word;}\f0 One\par Two}", "One\nTwo")]
    [InlineData(@"{\rtf1 Ol\'e1, \u8212?isso\'85}", "Olá, —isso…")]
    [InlineData(@"{\rtf1\uc2 a\u-10179\'3f\'3f\u-8704\'3f\'3f b}", "a\uD83D\uDE00 b")]
    [InlineData(@"{\rtf1 \{a\}\\b\~c}", @"{a}\b c")]
    [InlineData("{\\rtf1 One\\\nTwo\nthree}", "One\nTwothree")]
    [InlineData(@"{\rtf1 ", "")]
    public void Takes_only_the_words(string rich, string expected) => Assert.Equal(expected, RichText.Read(rich));

    [Theory]
    [InlineData("plain")]
    [InlineData(@"{\rtf1 a}}")]
    [InlineData(@"{\rtf1 \'zz}")]
    public void Says_when_it_is_damaged(string rich) => Assert.Throws<InvalidDataException>(() => RichText.Read(rich));
}
