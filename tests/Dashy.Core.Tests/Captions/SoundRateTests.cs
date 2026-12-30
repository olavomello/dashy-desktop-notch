using Dashy.Core.Captions;

namespace Dashy.Core.Tests.Captions;

public class SoundRateTests
{
    [Theory]
    [InlineData(48000)]
    [InlineData(44100)]
    [InlineData(16000)]
    [InlineData(8000)]
    public void Keeps_a_voice_as_it_is_in_pieces_of_any_size(int from)
    {
        var rate = new SoundRate(from);
        var tone = Tone(from, 440);
        var heard = new List<float>();
        for (var i = 0; i < tone.Length; i += 479)
        {
            heard.AddRange(rate.Convert(tone.AsSpan(i, Math.Min(479, tone.Length - i))));
        }

        Assert.InRange(heard.Count, Sound.Rate - 40, Sound.Rate);
        var expected = Tone(Sound.Rate, 440);
        for (var i = 200; i < heard.Count - 200; i++)
        {
            Assert.Equal(expected[i], heard[i], 0.01);
        }
    }

    [Fact]
    public void Leaves_out_what_would_come_back_as_another_sound()
    {
        var heard = new SoundRate(48000).Convert(Tone(48000, 12000));

        Assert.All(heard.Skip(200), sample => Assert.InRange(sample, -0.01f, 0.01f));
    }

    private static float[] Tone(int rate, double pitch) => [.. Enumerable.Range(0, rate).Select(i => (float)(0.5 * Math.Sin(2 * Math.PI * pitch * i / rate)))];
}
