namespace Dashy.Core.Prompter;

public enum ReadingStep
{
    CountingDown,
    Reading,
    Paused,
    Finished,
}

/// <summary>Moves through a script at the pace of the speaker. Call <see cref="Advance"/> often, from one thread.</summary>
public sealed class ScriptReading
{
    private readonly TimeProvider _time;
    private long _last;
    private TimeSpan _countdown;

    public ScriptReading(Script script, int pace, TimeSpan countdown, TimeProvider time)
    {
        (Script, Pace, _countdown, _time) = (script, pace, countdown, time);
        _last = time.GetTimestamp();
        Step = countdown > TimeSpan.Zero ? ReadingStep.CountingDown : ReadingStep.Reading;
    }

    public Script Script { get; }

    /// <summary>In words per minute.</summary>
    public int Pace { get; set; }

    public ReadingStep Step { get; private set; }

    /// <summary>In words of average length, from zero to the length of the script.</summary>
    public double Position { get; private set; }

    public int Word => Script.WordAt(Position);

    public double Progress => Script.Length == 0 ? 1 : Position / Script.Length;

    public int SecondsToStart => (int)Math.Ceiling(_countdown.TotalSeconds);

    public TimeSpan Left => TimeSpan.FromMinutes((Script.Length - Position) / Pace);

    public void Advance()
    {
        var now = _time.GetTimestamp();
        var passed = _time.GetElapsedTime(_last, now);
        _last = now;
        if (Step == ReadingStep.CountingDown)
        {
            _countdown -= passed;
            Step = _countdown > TimeSpan.Zero ? Step : ReadingStep.Reading;
        }
        else if (Step == ReadingStep.Reading)
        {
            Position = Math.Min(Position + (passed.TotalMinutes * Pace), Script.Length);
            Step = Position >= Script.Length ? ReadingStep.Finished : Step;
        }
    }

    /// <summary>Stops where it is, goes on from there, or starts over when it was finished.</summary>
    public void Toggle()
    {
        Advance();
        if (Step == ReadingStep.Finished)
        {
            Position = 0;
        }

        Step = Step is ReadingStep.Paused or ReadingStep.Finished ? ReadingStep.Reading : ReadingStep.Paused;
    }

    /// <summary>Goes to a word, for who lost the place or skipped a part.</summary>
    public void GoTo(int word)
    {
        Advance();
        if (Script.Words.Count == 0)
        {
            return;
        }

        Position = Script.Words[Math.Clamp(word, 0, Script.Words.Count - 1)].Start;
        Step = Step == ReadingStep.Finished ? ReadingStep.Paused : Step;
    }
}
