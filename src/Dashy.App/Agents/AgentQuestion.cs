using System.IO;
using System.Text;
using Dashy.App.Hosting;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>Asks an agent. The answer comes in pieces, which may be said on any thread.</summary>
/// <returns>Null on success, or the problem in the words of the agent, which may be empty.</returns>
internal delegate Task<string?> AskAgent(AgentKind agent, string question, byte[]? picture, Action<string> said, CancellationToken cancel);

internal enum QuestionState
{
    None,
    Answering,
    Answered,
    Failed,
}

/// <summary>One question at a time and its answer, kept only in memory.</summary>
internal sealed class AgentQuestion(AskAgent ask, Action<Action> onUi, ErrorLog log) : IDisposable
{
    private readonly StringBuilder _answer = new();
    private CancellationTokenSource? _running;

    public event EventHandler? Changed;

    public QuestionState State { get; private set; }

    public string Question { get; private set; } = "";

    public string Answer => _answer.ToString();

    /// <summary>What went wrong, in the words of the agent. May be empty.</summary>
    public string Problem { get; private set; } = "";

    public async Task AskAsync(AgentKind agent, string question, byte[]? picture)
    {
        Forget();
        var running = new CancellationTokenSource();
        _running = running;
        (State, Question) = (QuestionState.Answering, question);
        Changed?.Invoke(this, EventArgs.Empty);
        var problem = await TryAsync(agent, question, picture, running).ConfigureAwait(true);

        // In line behind the pieces that are still on their way.
        onUi(() => End(running, problem));
    }

    /// <summary>Keeps what was answered so far.</summary>
    public void Stop()
    {
        if (State == QuestionState.Answering)
        {
            Cancel();
            State = _answer.Length > 0 ? QuestionState.Answered : QuestionState.None;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Clear()
    {
        Forget();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => Cancel();

    private void Forget()
    {
        Cancel();
        _answer.Clear();
        (State, Question, Problem) = (QuestionState.None, "", "");
    }

    private void Cancel()
    {
        var running = _running;
        _running = null;
        running?.Cancel();
    }

    private async Task<string?> TryAsync(AgentKind agent, string question, byte[]? picture, CancellationTokenSource running)
    {
        try
        {
            return await ask(agent, question, picture, text => onUi(() => Add(running, text)), running.Token).ConfigureAwait(true);
        }
        catch (IOException e)
        {
            log.Write("ask agent", e);
            return "";
        }
        catch (OperationCanceledException)
        {
            return "";
        }
    }

    private void End(CancellationTokenSource running, string? problem)
    {
        running.Dispose();
        if (_running != running)
        {
            return; // Stopped, or another question took its place.
        }

        _running = null;
        Problem = problem ?? "";
        State = problem is null && _answer.Length > 0 ? QuestionState.Answered : QuestionState.Failed;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Add(CancellationTokenSource running, string text)
    {
        if (_running == running)
        {
            _answer.Append(text);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
