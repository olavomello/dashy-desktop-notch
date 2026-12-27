namespace Dashy.App.Hosting;

/// <summary>
/// The sign-in in progress. It lives outside the settings window, because people close that window
/// while they are still in the browser. Used from the UI thread.
/// </summary>
/// <param name="openPage">Opens a page in the browser. False when it could not.</param>
internal sealed class SignInSession(CalendarSession calendar, Func<Uri, bool> openPage, ErrorLog log) : IDisposable
{
    private CancellationTokenSource? _work;

    /// <summary>It started, was cancelled or ended.</summary>
    public event EventHandler? Changed;

    /// <summary>It ended without being cancelled, so there is a result to show.</summary>
    public event EventHandler? Finished;

    public bool IsRunning => _work is not null;

    /// <summary>What went wrong the last time, for the user. Null when nothing did.</summary>
    public string? Problem { get; private set; }

    public async Task StartAsync()
    {
        if (_work is not null)
        {
            return;
        }

        using var work = _work = new CancellationTokenSource();
        Problem = null;
        Changed?.Invoke(this, EventArgs.Empty);
        var problem = await SignInAsync(work.Token);
        _work = null;
        if (work.IsCancellationRequested)
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        Problem = problem;
        Changed?.Invoke(this, EventArgs.Empty);
        Finished?.Invoke(this, EventArgs.Empty);
    }

    public void Cancel() => _work?.Cancel();

    public void Dispose() => Cancel();

    private async Task<string?> SignInAsync(CancellationToken cancel)
    {
        try
        {
            var token = await GoogleSignIn.RunAsync(calendar.Google!, openPage, cancel);
            return cancel.IsCancellationRequested ? null : token is null ? Strings.SignInRefused : calendar.SetGoogle(token);
        }
        catch (OperationCanceledException)
        {
            return Strings.SignInTimedOut;
        }
        catch (Exception e)
        {
            log.Write("sign in", e);
            return Strings.SignInFailed;
        }
    }
}
