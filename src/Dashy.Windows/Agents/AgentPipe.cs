using System.Buffers.Binary;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using Dashy.Core.Agents;
using Dashy.Windows.Interop;

namespace Dashy.Windows.Agents;

/// <summary>
/// Where agents talk to Dashy: a pipe of this computer that only programs of the same Windows user can open. Each call
/// brings one event and gets one answer.
/// </summary>
public sealed class AgentPipe : IDisposable
{
    /// <summary>In bytes. Larger events are left to the agent's own screen.</summary>
    public const int MaxEvent = 4 * 1024 * 1024;

    private const PipeOptions Options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
    private const int HeaderLength = 5;
    private static readonly TimeSpan ReadLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    private readonly CancellationTokenSource _stop = new();
    private readonly string _name;
    private readonly Func<AgentEvent, int, CancellationToken, Task<AgentAnswer>> _answer;
    private readonly Action<Exception> _onError;

    /// <param name="answer">
    /// Receives the event, the process of the agent and a token that ends when the agent stops waiting. Runs on any thread.
    /// </param>
    /// <exception cref="IOException">The pipe could not be opened.</exception>
    /// <exception cref="UnauthorizedAccessException">Another program has the pipe.</exception>
    public AgentPipe(string name, Func<AgentEvent, int, CancellationToken, Task<AgentAnswer>> answer, Action<Exception> onError)
    {
        (_name, _answer, _onError) = (name, answer, onError);
        _ = ListenAsync(Open(PipeOptions.FirstPipeInstance));
    }

    /// <summary>One pipe for each folder of data, so a copy under test never talks to the one in use.</summary>
    public static string NameFor(string dataFolder) =>
        $"Dashy.Agents.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(dataFolder).ToUpperInvariant())))[..16]}";

    /// <summary>Reports an event and waits for the answer. Any problem leaves the decision to the agent.</summary>
    /// <param name="patience">How long to look for Dashy, which may be closed.</param>
    public static AgentAnswer Send(string name, AgentKind agent, byte[] json, TimeSpan patience)
    {
        if (json.Length is 0 or > MaxEvent)
        {
            return AgentAnswer.None;
        }

        try
        {
            using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.CurrentUserOnly);
            pipe.Connect(patience);
            var message = new byte[HeaderLength + json.Length];
            message[0] = (byte)agent;
            BinaryPrimitives.WriteInt32LittleEndian(message.AsSpan(1), json.Length);
            json.CopyTo(message, HeaderLength);
            pipe.Write(message);
            return pipe.ReadByte() switch { (int)AgentAnswer.Allow => AgentAnswer.Allow, (int)AgentAnswer.Deny => AgentAnswer.Deny, _ => AgentAnswer.None };
        }
        catch (Exception e) when (e is IOException or TimeoutException or UnauthorizedAccessException)
        {
            return AgentAnswer.None;
        }
    }

    public void Dispose() => _stop.Cancel();

    private NamedPipeServerStream Open(PipeOptions more = PipeOptions.None) =>
        new(_name, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, Options | more);

    private async Task ListenAsync(NamedPipeServerStream? pipe)
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                pipe ??= Open();
                await pipe.WaitForConnectionAsync(_stop.Token).ConfigureAwait(false);
                _ = ServeAsync(pipe);
                pipe = null;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _onError(e);
                pipe?.Dispose();
                pipe = null;
                await Task.Delay(RetryDelay, _stop.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }

        pipe?.Dispose();
    }

    private async Task ServeAsync(NamedPipeServerStream pipe)
    {
        await using var _ = pipe.ConfigureAwait(false);
        using var gone = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        var watching = Task.CompletedTask;
        try
        {
            var answer = AgentAnswer.None;
            if (await ReadAsync(pipe).ConfigureAwait(false) is { } happened)
            {
                watching = WatchAsync(pipe, gone);
                answer = await AskAsync(pipe, happened, gone.Token).ConfigureAwait(false);
            }

            if (!gone.IsCancellationRequested)
            {
                await pipe.WriteAsync(new[] { (byte)answer }, _stop.Token).ConfigureAwait(false);

                // Closing now could lose the answer on its way. The agent closes its side once it has read it.
                await Task.WhenAny(watching, Task.Delay(ReadLimit, _stop.Token)).ConfigureAwait(false);
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException)
        {
            // The agent went away, which also happens when the user answers on its own screen.
        }
        finally
        {
            // A reading still in progress would keep the pipe open, and the agent waiting.
            await gone.CancelAsync().ConfigureAwait(false);
            await watching.ConfigureAwait(false);
        }
    }

    /// <summary>A failure here must not decide anything nor keep the agent waiting.</summary>
    private async Task<AgentAnswer> AskAsync(NamedPipeServerStream pipe, AgentEvent happened, CancellationToken gone)
    {
        try
        {
            var process = NativeMethods.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var client) ? AgentProcess.Find((int)client) : 0;
            return await _answer(happened, process, gone).ConfigureAwait(false);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _onError(e);
            return AgentAnswer.None;
        }
    }

    private async Task<AgentEvent?> ReadAsync(NamedPipeServerStream pipe)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        limit.CancelAfter(ReadLimit);
        var header = new byte[HeaderLength];
        await pipe.ReadExactlyAsync(header, limit.Token).ConfigureAwait(false);
        var (agent, length) = ((AgentKind)header[0], BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1)));
        if (!Enum.IsDefined(agent) || length is <= 0 or > MaxEvent)
        {
            // Not even an answer: the other side may still be writing and would never read it.
            throw new IOException("Unknown message.");
        }

        var json = new byte[length];
        await pipe.ReadExactlyAsync(json, limit.Token).ConfigureAwait(false);
        return AgentEvent.Parse(agent, Encoding.UTF8.GetString(json));
    }

    /// <summary>The agent sends nothing more, so a reading only ends when it is gone.</summary>
    private static async Task WatchAsync(NamedPipeServerStream pipe, CancellationTokenSource gone)
    {
        try
        {
            _ = await pipe.ReadAsync(new byte[1], gone.Token).ConfigureAwait(false);
            await gone.CancelAsync().ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The call is over.
        }
    }
}
