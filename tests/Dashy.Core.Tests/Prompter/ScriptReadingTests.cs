using Dashy.Core.Prompter;

namespace Dashy.Core.Tests.Prompter;

public class ScriptReadingTests
{
    private static readonly Script Hundred = Script.Parse(string.Join(' ', Enumerable.Repeat("word", 100)));
    private readonly ManualTime _time = new();

    [Fact]
    public void Counts_down_and_then_follows_the_pace()
    {
        var reading = Start(TimeSpan.FromSeconds(3));
        Pass(reading, 1);
        Assert.Equal((ReadingStep.CountingDown, 2, 0.0), (reading.Step, reading.SecondsToStart, reading.Position));

        Pass(reading, 2);
        Pass(reading, 30);
        Assert.Equal((ReadingStep.Reading, 50.0), (reading.Step, Math.Round(reading.Position, 6)));
        Assert.Equal(30, reading.Left.TotalSeconds, 3);

        reading.Pace = 50;
        Pass(reading, 60);
        Assert.Equal((ReadingStep.Finished, 1.0), (reading.Step, reading.Progress));
    }

    [Fact]
    public void Pauses_goes_on_and_starts_over()
    {
        var reading = Start(TimeSpan.Zero);
        Pass(reading, 6);
        reading.Toggle();
        Pass(reading, 60);
        Assert.Equal((ReadingStep.Paused, 10.0), (reading.Step, Math.Round(reading.Position, 6)));

        reading.Toggle();
        Pass(reading, 60);
        Assert.Equal(ReadingStep.Finished, reading.Step);

        reading.Toggle();
        Assert.Equal((ReadingStep.Reading, 0.0), (reading.Step, reading.Position));
    }

    [Fact]
    public void Goes_to_a_word()
    {
        var reading = Start(TimeSpan.Zero);
        reading.GoTo(40);
        Assert.Equal((ReadingStep.Reading, 40), (reading.Step, reading.Word));

        reading.GoTo(-5);
        Assert.Equal(0, reading.Word);

        Pass(reading, 100);
        reading.GoTo(900);
        Assert.Equal((ReadingStep.Paused, 99), (reading.Step, reading.Word));
    }

    [Fact]
    public void An_empty_script_is_over_at_once()
    {
        var reading = new ScriptReading(Script.Parse(""), 100, TimeSpan.Zero, _time);
        reading.GoTo(3);
        Pass(reading, 1);

        Assert.Equal((ReadingStep.Finished, 1.0, -1), (reading.Step, reading.Progress, reading.Word));
    }

    private ScriptReading Start(TimeSpan countdown) => new(Hundred, 100, countdown, _time);

    private void Pass(ScriptReading reading, int seconds)
    {
        _time.Advance(TimeSpan.FromSeconds(seconds));
        reading.Advance();
    }
}
