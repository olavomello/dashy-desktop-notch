using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows.Threading;
using Dashy.App.Captions;
using Dashy.App.Hosting;
using Dashy.Core.Captions;

namespace Dashy.App.Tests.Captions;

public sealed class ListenSessionTests : IDisposable
{
    private static readonly CaptionSettings Settings = new();
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly ErrorLog _log;

    public ListenSessionTests() => _log = new ErrorLog(Path.Combine(_folder, "log"));

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Asks_before_it_downloads_and_says_when_it_could_not() => OnWindowThread(async () =>
    {
        var requests = 0;
        using var models = new SpeechModels(new Answer(() =>
        {
            requests++;
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }), _folder);
        using var session = new ListenSession(models, NoParts(), TimeProvider.System, _log);

        await session.PressAsync(Settings);
        Assert.Equal((ListenStep.Asking, 0), (session.Step, requests));

        await session.PressAsync(Settings);
        Assert.Equal((ListenStep.DownloadFailed, 1), (session.Step, requests));
        Assert.Equal(SpeechModel.Voice.Size + SpeechModel.Of(SpeechModelKind.Fast).Size, session.MissingFor(Settings));
    });

    [Fact]
    public void Never_keeps_a_file_that_is_not_the_published_one() => OnWindowThread(async () =>
    {
        using var models = new SpeechModels(new Answer(() => new HttpResponseMessage { Content = new ByteArrayContent(new byte[SpeechModel.Voice.Size]) }), _folder);
        using var session = new ListenSession(models, NoParts(), TimeProvider.System, _log);

        await session.PressAsync(Settings);
        await session.PressAsync(Settings);

        Assert.Equal(ListenStep.DownloadFailed, session.Step);
        Assert.Empty(Directory.GetFiles(_folder, "*.bin*"));
    });

    [Fact]
    public void Shows_what_is_said_until_it_is_stopped() => OnWindowThread(async () =>
    {
        PretendDownloaded();
        using var models = new SpeechModels(new Answer(() => throw new InvalidOperationException()), _folder);
        var parts = new Parts();
        using var session = new ListenSession(models, new ListenParts(_ => parts, _ => parts), TimeProvider.System, _log);
        var said = new TaskCompletionSource();
        session.Changed += (_, _) =>
        {
            if (session.Saying == "Good morning")
            {
                said.TrySetResult();
            }
        };

        var listening = session.PressAsync(Settings);
        await said.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(ListenStep.Listening, session.Step);

        session.Stop();
        await listening.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal((ListenStep.Off, ""), (session.Step, session.Saying));
        Assert.Equal(2, parts.Closed);
    });

    [Fact]
    public void Says_why_it_cannot_listen() => OnWindowThread(async () =>
    {
        PretendDownloaded();
        using var models = new SpeechModels(new Answer(() => throw new InvalidOperationException()), _folder);
        using var noReader = new ListenSession(models, NoParts(), TimeProvider.System, _log);
        await noReader.PressAsync(Settings);
        Assert.Equal(ListenStep.CannotRun, noReader.Step);

        using var noSound = new ListenSession(models, new ListenParts(_ => new Parts(), _ => throw new IOException()), TimeProvider.System, _log);
        await noSound.PressAsync(Settings);
        Assert.Equal(ListenStep.CannotHear, noSound.Step);
    });

    private static ListenParts NoParts() => new(_ => throw new DllNotFoundException(), _ => throw new IOException());

    private static void OnWindowThread(Func<Task> test)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var frame = new DispatcherFrame();
            Run();
            Dispatcher.PushFrame(frame);

            async void Run()
            {
                error = await Record.ExceptionAsync(test);
                frame.Continue = false;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
    }

    private void PretendDownloaded()
    {
        File.WriteAllText(Path.Combine(_folder, SpeechModel.Voice.FileName), "");
        File.WriteAllText(Path.Combine(_folder, SpeechModel.Of(SpeechModelKind.Fast).FileName), "");
    }

    private sealed class Answer(Func<HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(answer());
    }

    private sealed class Parts : ISpeechReader, ISoundSource
    {
        public int Closed { get; private set; }

        public float[] Take() => new float[Sound.Samples(1)];

        public IReadOnlyList<SoundSpan> FindSpeech(float[] sound) => [new(0, sound.Length)];

        public string Read(float[] speech, CancellationToken cancel) => "Good morning";

        public void Dispose() => Closed++;
    }
}
