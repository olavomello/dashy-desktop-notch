using Dashy.App.Hosting;
using Dashy.Core.Captions;

namespace Dashy.App.Captions;

internal enum ListenStep
{
    Off,

    /// <summary>The user has to agree to the download.</summary>
    Asking,
    Downloading,
    Starting,
    Listening,
    DownloadFailed,

    /// <summary>This computer cannot run the model, usually for lack of a part of the system.</summary>
    CannotRun,
    CannotHear,
}

/// <summary>What the work needs from the outside, so tests can do without sound and models.</summary>
internal sealed record ListenParts(Func<CaptionSettings, ISpeechReader> OpenReader, Func<CaptionSettings, ISoundSource> OpenSound);

/// <summary>Turns what is said into captions. Used from the UI thread; the work runs elsewhere.</summary>
internal sealed class ListenSession(SpeechModels models, ListenParts parts, TimeProvider time, ErrorLog log) : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    private CancellationTokenSource? _working;

    public event EventHandler? Changed;

    /// <summary>False while something else fills the notch. A download that ends then does not take its place.</summary>
    public Func<bool> CanStart { get; set; } = () => true;

    public ListenStep Step { get; private set; }

    /// <summary>Of the download, from 0 to 1.</summary>
    public double Progress { get; private set; }

    public string Said { get; private set; } = "";

    public string Saying { get; private set; } = "";

    public long MissingFor(CaptionSettings settings) => models.Missing(settings.Model);

    /// <summary>What comes next: asks for the download, downloads, starts, or gives up on the download.</summary>
    public async Task PressAsync(CaptionSettings settings)
    {
        if (Step == ListenStep.Downloading)
        {
            Stop();
            return;
        }

        if (Step is ListenStep.Starting or ListenStep.Listening)
        {
            return;
        }

        if (MissingFor(settings) > 0)
        {
            if (Step is not (ListenStep.Asking or ListenStep.DownloadFailed))
            {
                GoTo(ListenStep.Asking);
                return;
            }

            if (!await DownloadAsync(settings))
            {
                return;
            }

            if (!CanStart())
            {
                GoTo(ListenStep.Off);
                return;
            }
        }

        await ListenAsync(settings);
    }

    public void Stop()
    {
        _working?.Cancel();
        _working = null;
        (Said, Saying) = ("", "");
        GoTo(ListenStep.Off);
    }

    public void Dispose() => _working?.Cancel();

    private async Task<bool> DownloadAsync(CaptionSettings settings)
    {
        var working = _working = new CancellationTokenSource();
        Progress = 0;
        GoTo(ListenStep.Downloading);
        try
        {
            var progress = new Progress<double>(value => ShowProgress(working, value));
            await Task.Run(() => models.DownloadAsync(settings.Model, progress, working.Token), CancellationToken.None);
        }
        catch (Exception e)
        {
            Fail(working, ListenStep.DownloadFailed, "download the voice model", e);
            return false;
        }

        return _working == working;
    }

    private void ShowProgress(CancellationTokenSource working, double value)
    {
        // Only whole steps, or it would draw thousands of times.
        if (_working == working && Step == ListenStep.Downloading && (int)(value * 100) != (int)(Progress * 100))
        {
            Progress = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task ListenAsync(CaptionSettings settings)
    {
        var working = _working = new CancellationTokenSource();
        var ui = SynchronizationContext.Current ?? throw new InvalidOperationException("Not on the UI thread.");
        GoTo(ListenStep.Starting);
        ISpeechReader reader;
        try
        {
            reader = await Task.Run(() => parts.OpenReader(settings), CancellationToken.None);
        }
        catch (Exception e)
        {
            Fail(working, ListenStep.CannotRun, "start the captions", e);
            return;
        }

        try
        {
            await Task.Factory.StartNew(() => Write(settings, reader, working, ui), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        catch (Exception e)
        {
            Fail(working, ListenStep.CannotHear, "listen", e);
        }
    }

    private void Write(CaptionSettings settings, ISpeechReader reader, CancellationTokenSource working, SynchronizationContext ui)
    {
        using (reader)
        {
            if (working.IsCancellationRequested)
            {
                return;
            }

            // The meeting goes first.
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
            using var sound = parts.OpenSound(settings);
            var writer = new CaptionWriter(sound, reader, time);
            Tell(ui, working, () => GoTo(ListenStep.Listening));
            while (!working.Token.WaitHandle.WaitOne(Interval))
            {
                if (writer.Write(working.Token) is { } text)
                {
                    Tell(ui, working, () => Show(text));
                }
            }
        }
    }

    private void Tell(SynchronizationContext ui, CancellationTokenSource working, Action action) => ui.Post(
        _ =>
        {
            if (_working == working)
            {
                action();
            }
        },
        null);

    private void Show((string Said, string Saying) text)
    {
        (Said, Saying) = text;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Fail(CancellationTokenSource working, ListenStep step, string action, Exception problem)
    {
        // Stopping ends the work with an exception too.
        if (_working == working)
        {
            log.Write(action, problem);
            _working = null;
            GoTo(step);
        }
    }

    private void GoTo(ListenStep step)
    {
        Step = step;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
