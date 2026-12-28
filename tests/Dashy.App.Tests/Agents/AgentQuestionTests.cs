using System.IO;
using Dashy.App.Agents;
using Dashy.App.Hosting;
using Dashy.Core.Agents;

namespace Dashy.App.Tests.Agents;

public sealed class AgentQuestionTests : IDisposable
{
    private readonly string _log = Path.Combine(Path.GetTempPath(), $"dashy-{Guid.NewGuid():N}.log");
    private readonly List<(TaskCompletionSource<string?> End, Action<string> Say, CancellationToken Cancel)> _asked = [];
    private readonly AgentQuestion _question;

    public AgentQuestionTests() => _question = new AgentQuestion(
        (_, _, _, said, cancel) =>
        {
            var end = new TaskCompletionSource<string?>();
            _asked.Add((end, said, cancel));
            return end.Task;
        },
        action => action(),
        new ErrorLog(_log));

    public void Dispose()
    {
        _question.Dispose();
        File.Delete(_log);
    }

    [Fact]
    public async Task Joins_the_pieces_of_the_answer()
    {
        var asking = _question.AskAsync(AgentKind.Codex, "Why?", null);
        Assert.Equal(QuestionState.Answering, _question.State);
        _asked[0].Say("Be");
        _asked[0].Say("cause");
        _asked[0].End.SetResult(null);
        await asking;

        Assert.Equal((QuestionState.Answered, "Why?", "Because"), (_question.State, _question.Question, _question.Answer));
    }

    [Fact]
    public async Task Tells_what_the_agent_complained_about()
    {
        var asking = _question.AskAsync(AgentKind.Codex, "Why?", null);
        _asked[0].End.SetResult("Limit reached");
        await asking;

        Assert.Equal((QuestionState.Failed, "Limit reached"), (_question.State, _question.Problem));
    }

    [Fact]
    public async Task A_broken_program_or_an_empty_answer_is_a_failure()
    {
        var asking = _question.AskAsync(AgentKind.Codex, "Why?", null);
        _asked[0].End.SetException(new IOException("Closed."));
        await asking;
        Assert.Equal(QuestionState.Failed, _question.State);

        asking = _question.AskAsync(AgentKind.Codex, "Why?", null);
        _asked[1].End.SetResult(null);
        await asking;
        Assert.Equal(QuestionState.Failed, _question.State);
    }

    [Fact]
    public async Task Stopping_keeps_what_was_answered_and_ignores_what_comes_late()
    {
        var asking = _question.AskAsync(AgentKind.Codex, "Why?", null);
        _asked[0].Say("Be");
        _question.Stop();
        _asked[0].Say("cause");
        _asked[0].End.SetCanceled(_asked[0].Cancel);
        await asking;

        Assert.True(_asked[0].Cancel.IsCancellationRequested);
        Assert.Equal((QuestionState.Answered, "Be"), (_question.State, _question.Answer));
    }

    [Fact]
    public async Task Stopping_before_any_word_forgets_the_question()
    {
        var asking = _question.AskAsync(AgentKind.Codex, "Why?", null);
        _question.Stop();
        _asked[0].End.SetCanceled(_asked[0].Cancel);
        await asking;

        Assert.Equal(QuestionState.None, _question.State);
    }

    [Fact]
    public async Task A_new_question_replaces_the_one_before()
    {
        var first = _question.AskAsync(AgentKind.Codex, "One?", null);
        _asked[0].Say("1");
        var second = _question.AskAsync(AgentKind.Claude, "Two?", null);
        _asked[0].Say("1");
        _asked[0].End.SetResult(null);
        await first;
        _asked[1].Say("2");
        _asked[1].End.SetResult(null);
        await second;

        Assert.True(_asked[0].Cancel.IsCancellationRequested);
        Assert.Equal(("Two?", "2"), (_question.Question, _question.Answer));
    }
}
