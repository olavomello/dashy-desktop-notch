using System.Text;
using Dashy.Core.Agents;
using Dashy.Windows.Agents;

namespace Dashy.Windows.Tests;

public sealed class AgentPipeTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);
    private static readonly byte[] Ask = Encoding.UTF8.GetBytes(
        """{"session_id":"s","cwd":"C:\\é","hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"ls"}}""");

    private readonly string _name = AgentPipe.NameFor(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

    [Theory]
    [InlineData(AgentAnswer.Allow)]
    [InlineData(AgentAnswer.Deny)]
    [InlineData(AgentAnswer.None)]
    public void Brings_the_event_and_takes_the_answer_back(AgentAnswer answer)
    {
        AgentEvent? seen = null;
        using var pipe = Listen((happened, _) =>
        {
            seen = happened;
            return Task.FromResult(answer);
        });

        Assert.Equal(answer, AgentPipe.Send(_name, AgentKind.Codex, Ask, Patience));
        Assert.Equal((AgentKind.Codex, @"C:\é", "ls"), (seen!.Agent, seen.Folder, seen.Request!.Detail));
    }

    [Fact]
    public async Task Serves_many_agents_at_once()
    {
        // Nobody holds a thread while waiting, since a small computer has few of them.
        var (arrived, everybody) = (0, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        using var pipe = Listen(async (_, _) =>
        {
            if (Interlocked.Increment(ref arrived) == 5)
            {
                everybody.SetResult();
            }

            await everybody.Task.WaitAsync(Patience);
            return AgentAnswer.Allow;
        });

        var calls = Enumerable.Range(0, 5).Select(_ => Task.Factory.StartNew(
            () => AgentPipe.Send(_name, AgentKind.Claude, Ask, Patience), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default));

        Assert.All(await Task.WhenAll(calls), a => Assert.Equal(AgentAnswer.Allow, a));
    }

    [Fact]
    public async Task Knows_when_the_agent_stops_waiting()
    {
        var asked = new TaskCompletionSource<CancellationToken>();
        using var pipe = Listen(async (_, gone) =>
        {
            asked.SetResult(gone);
            await Task.Delay(Timeout.Infinite, gone);
            return AgentAnswer.Allow;
        });

        using (var client = new System.IO.Pipes.NamedPipeClientStream(".", _name, System.IO.Pipes.PipeDirection.InOut))
        {
            await client.ConnectAsync(TestContext.Current.CancellationToken);
            await client.WriteAsync(new byte[] { 0, (byte)Ask.Length, 0, 0, 0 }, TestContext.Current.CancellationToken);
            await client.WriteAsync(Ask, TestContext.Current.CancellationToken);
            await asked.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        }

        Assert.True((await asked.Task).WaitHandle.WaitOne(Patience));
    }

    [Fact]
    public void A_problem_leaves_the_decision_to_the_agent()
    {
        Assert.Equal(AgentAnswer.None, AgentPipe.Send(_name, AgentKind.Claude, Ask, TimeSpan.FromMilliseconds(50)));

        var errors = 0;
        using var pipe = new AgentPipe(_name, (_, _, _) => throw new InvalidOperationException(), _ => errors++);

        Assert.Equal(AgentAnswer.None, AgentPipe.Send(_name, AgentKind.Claude, Ask, Patience));
        Assert.Equal(AgentAnswer.None, AgentPipe.Send(_name, AgentKind.Claude, "nonsense"u8.ToArray(), Patience));
        Assert.Equal(AgentAnswer.None, AgentPipe.Send(_name, (AgentKind)9, Ask, Patience));
        Assert.Equal(1, errors);
    }

    [Fact]
    public void Finds_the_program_behind_a_helper()
    {
        using var shell = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c \"ping -n 20 127.0.0.1 >nul\"") { CreateNoWindow = true })!;
        try
        {
            Assert.Equal(Environment.ProcessId, AgentProcess.Find(shell.Id));
            Assert.Contains(shell.Id, AgentProcess.Running());
            Assert.Equal(0, AgentProcess.Find(int.MaxValue));
            Assert.False(AgentProcess.BringForward(int.MaxValue, ""));
            Assert.True(AgentProcess.IsInside(shell.Id, Path.GetFileName(Environment.ProcessPath!)));
            Assert.False(AgentProcess.IsInside(shell.Id, "nobody.exe"));
        }
        finally
        {
            shell.Kill(entireProcessTree: true);
        }
    }

    private AgentPipe Listen(Func<AgentEvent, CancellationToken, Task<AgentAnswer>> answer) =>
        new(_name, (happened, _, gone) => answer(happened, gone), e => Assert.Fail(e.ToString()));
}
