using System.Globalization;
using Dashy.Core.Captions;

namespace Dashy.Core.Tests.Captions;

public class CaptionTests
{
    private readonly ManualTime _time = new();

    [Fact]
    public void Silence_leaves_only_the_start_of_a_possible_word()
    {
        Assert.Equal(new SpeechCut(null, false, Sound.Samples(1.5)), SpeechCutter.Cut([], Sound.Samples(2)));
        Assert.Equal(0, SpeechCutter.Cut([], Sound.Samples(0.2)).Done);
    }

    [Fact]
    public void A_sentence_ends_with_a_pause()
    {
        var speech = new[] { Span(1, 2), Span(2.2, 4) };

        Assert.Equal(new SpeechCut(new(Sound.Samples(1), Sound.Samples(4.3)), false, 0), SpeechCutter.Cut(speech, Sound.Samples(4.3)));
        Assert.Equal(new SpeechCut(Span(1, 4), true, Sound.Samples(4)), SpeechCutter.Cut(speech, Sound.Samples(4.7)));
    }

    [Fact]
    public void A_long_sentence_is_cut_where_the_speaker_took_a_breath()
    {
        var end = Sound.Samples(11);

        Assert.Equal(new SpeechCut(Span(0, 6), true, Sound.Samples(6)), SpeechCutter.Cut([Span(0, 1), Span(1.2, 6), Span(6.2, 11)], end));
        Assert.Equal(new SpeechCut(Span(0, 11), true, end), SpeechCutter.Cut([Span(0, 1), Span(1.2, 11)], end));
    }

    [Fact]
    public void Captions_keep_what_was_said_and_replace_what_goes_on()
    {
        var text = new CaptionText();
        text.Add(" Good  mor", isFinal: false);
        Assert.Equal(("", "Good mor"), (text.Said, text.Saying));

        text.Add("Good morning.", isFinal: true);
        text.Add("How are", isFinal: false);
        Assert.Equal(("Good morning.", "How are"), (text.Said, text.Saying));

        text.Add("How are you?", isFinal: true);
        Assert.Equal(("Good morning. How are you?", ""), (text.Said, text.Saying));
    }

    [Fact]
    public void Old_captions_are_forgotten()
    {
        var text = new CaptionText();
        for (var i = 0; i < 1000; i++)
        {
            text.Add($"word{i}", isFinal: true);
        }

        Assert.InRange(text.Said.Length, 1000, 1200);
        Assert.StartsWith("word", text.Said, StringComparison.Ordinal);
        Assert.EndsWith("word999", text.Said, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[Music] Hello (laughs) there", "Hello there")]
    [InlineData("♪ ♪", "")]
    [InlineData("...", "")]
    [InlineData("Legendas pela comunidade Amara.org", "")]
    public void Leaves_out_what_nobody_said(string text, string expected) => Assert.Equal(expected, CaptionText.Clean(text));

    [Fact]
    public void Moments_with_nothing_become_silence()
    {
        var sound = new SteadySound(_time);
        sound.Add([1, 1]);
        Assert.Equal([1, 1], sound.Take());

        _time.Advance(1300);
        Assert.Equal(Sound.Samples(1) - 2, sound.Take().Length);
        Assert.Empty(sound.Take());
    }

    [Fact]
    public void Many_sources_are_heard_as_one()
    {
        var (first, second) = (new FakeSound(), new FakeSound());
        using var mixer = new SoundMixer([first, second]);
        first.Next = [0.5f, 0.9f, 0.1f];
        second.Next = [0.25f, 0.9f];
        Assert.Equal([0.75f, 1f], mixer.Take());

        second.Next = [0.2f];
        Assert.Equal(0.3f, Assert.Single(mixer.Take()), 3);
    }

    [Fact]
    public void Writes_while_a_sentence_goes_on_and_when_it_ends()
    {
        var (sound, reader) = (new FakeSound(), new FakeReader());
        var writer = new CaptionWriter(sound, reader, _time);
        Assert.Null(writer.Write(TestContext.Current.CancellationToken));

        (sound.Next, reader.Speech, reader.Text) = (new float[Sound.Samples(2)], [Span(0, 2)], "Good mor");
        Assert.Equal(("", "Good mor"), writer.Write(TestContext.Current.CancellationToken));

        // Too little is new.
        sound.Next = new float[Sound.Samples(0.5)];
        Assert.Null(writer.Write(TestContext.Current.CancellationToken));

        (sound.Next, reader.Text) = (new float[Sound.Samples(1)], "Good morning.");
        Assert.Equal(("Good morning.", ""), writer.Write(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void A_slow_computer_rests_and_then_skips_to_now()
    {
        var (sound, reader) = (new FakeSound(), new FakeReader { Speech = [Span(0, 100)], Text = "x", Reading = () => _time.Advance(4000) });
        var writer = new CaptionWriter(sound, reader, _time);
        sound.Next = new float[Sound.Samples(2)];
        Assert.NotNull(writer.Write(TestContext.Current.CancellationToken));

        sound.Next = new float[Sound.Samples(5)];
        Assert.Null(writer.Write(TestContext.Current.CancellationToken));

        sound.Next = new float[Sound.Samples(60)];
        Assert.NotNull(writer.Write(TestContext.Current.CancellationToken));
        Assert.Equal(SpeechCutter.Longest, reader.Length);
    }

    [Fact]
    public void Settings_are_brought_back_to_what_exists()
    {
        var odd = new CaptionSettings { Language = "xx", Model = (SpeechModelKind)9 }.Sanitize();

        Assert.Equal((null, SpeechModelKind.Fast), (odd.Language, odd.Model));
        Assert.Equal("pt", odd.LanguageOr(CultureInfo.GetCultureInfo("pt-BR")));
        Assert.Equal("en", odd.LanguageOr(CultureInfo.GetCultureInfo("fi-FI")));
        Assert.Equal("es", new CaptionSettings { Language = "es" }.LanguageOr(CultureInfo.GetCultureInfo("pt-BR")));
        Assert.All(Enum.GetValues<SpeechModelKind>(), k => Assert.Equal("https", SpeechModel.Of(k).Address.Scheme));
    }

    private static SoundSpan Span(double start, double end) => new(Sound.Samples(start), Sound.Samples(end));

    private sealed class FakeSound : ISoundSource
    {
        public float[] Next { get; set; } = [];

        public float[] Take()
        {
            var taken = Next;
            Next = [];
            return taken;
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeReader : ISpeechReader
    {
        public IReadOnlyList<SoundSpan> Speech { get; set; } = [];

        public string Text { get; set; } = "";

        public Action Reading { get; init; } = () => { };

        public int Length { get; private set; }

        public IReadOnlyList<SoundSpan> FindSpeech(float[] sound) => Speech;

        public string Read(float[] speech, CancellationToken cancel)
        {
            Length = speech.Length;
            Reading();
            return Text;
        }

        public void Dispose()
        {
        }
    }
}
