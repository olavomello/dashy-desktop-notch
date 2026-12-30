using System.Text;
using Dashy.Core.Captions;
using Whisper.net;

namespace Dashy.Speech;

/// <summary>Reads speech with Whisper. Use it from one thread.</summary>
public sealed class WhisperReader : ISpeechReader
{
    /// <summary>The model reads 30 seconds at a time, in 1500 steps. Reading only as much as there is makes it many times faster.</summary>
    private const int StepsPerSecond = 50;
    private const int SpareSteps = 100;
    private const int StepsPerToken = 5;
    private static readonly int[] Sizes = [256, 384, 640, 1500];

    /// <summary>Sounds shorter than this are not read.</summary>
    private static readonly int Shortest = Sound.Samples(1.1);

    private readonly WhisperFactory _factory;
    private readonly WhisperVadFactory _voiceFactory;
    private readonly WhisperVadProcessor _voice;
    private readonly Dictionary<int, WhisperProcessor> _processors = [];
    private readonly string _language;

    /// <exception cref="Exception">The model is damaged, or this computer cannot run it.</exception>
    public WhisperReader(string model, string voiceModel, string language)
    {
        _language = language;
        _factory = WhisperFactory.FromPath(model);
        try
        {
            _voiceFactory = WhisperVadFactory.FromPath(voiceModel);
            _voice = _voiceFactory.CreateBuilder().WithThreads(1).Build();
        }
        catch
        {
            _voiceFactory?.Dispose();
            _factory.Dispose();
            throw;
        }
    }

    /// <summary>Leaves room for the meeting itself.</summary>
    private static int Threads => Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    public IReadOnlyList<SoundSpan> FindSpeech(float[] sound) =>
        [.. _voice.DetectSpeech(sound).Select(s => new SoundSpan(Place(s.Start), Place(s.End))).Where(s => s.End > s.Start)];

    public string Read(float[] speech, CancellationToken cancel)
    {
        if (speech.Length < Shortest)
        {
            Array.Resize(ref speech, Shortest);
        }

        var steps = (speech.Length * StepsPerSecond / Sound.Rate) + SpareSteps;
        var size = Sizes.First(s => s >= steps || s == Sizes[^1]);
        if (!_processors.TryGetValue(size, out var processor))
        {
            // Without a limit, a word that repeats itself, or trying again, may take many seconds.
            processor = _factory.CreateBuilder()
                .WithLanguage(_language)
                .WithThreads(Threads)
                .WithNoContext()
                .WithSingleSegment()
                .WithAudioContextSize(size)
                .WithMaxTokensPerSegment(size / StepsPerToken)
                .WithTemperatureInc(0)
                .Build();
            _processors.Add(size, processor);
        }

        return ReadAsync(processor, speech, cancel).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        foreach (var processor in _processors.Values)
        {
            processor.Dispose();
        }

        _voice.Dispose();
        _voiceFactory.Dispose();
        _factory.Dispose();
    }

    private static int Place(TimeSpan time) => Sound.Samples(Math.Max(time.TotalSeconds, 0));

    private static async Task<string> ReadAsync(WhisperProcessor processor, float[] speech, CancellationToken cancel)
    {
        var text = new StringBuilder();
        await foreach (var segment in processor.ProcessAsync(speech, cancel).ConfigureAwait(false))
        {
            text.Append(segment.Text);
        }

        return text.ToString();
    }
}
