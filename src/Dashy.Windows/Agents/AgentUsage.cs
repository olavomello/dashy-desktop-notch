using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Dashy.Core.Agents;

namespace Dashy.Windows.Agents;

/// <summary>
/// Asks the program of an agent how much of the plan is used. The program uses its own sign-in, which Dashy never
/// sees, and none of these questions reaches a model or counts against the plan.
/// </summary>
/// <param name="folder">Where the programs run. They must find no project there.</param>
public sealed class AgentUsage(string folder, TimeProvider time)
{
    private const int LongestMessage = 4 * 1024 * 1024;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>Null when the agent has no program on this computer.</summary>
    /// <exception cref="IOException">The program did not answer as expected.</exception>
    public async Task<IReadOnlyList<AgentLimit>?> ReadAsync(AgentKind agent, CancellationToken cancel)
    {
        if (Find(agent) is not { } program)
        {
            return null;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(Patience);
        try
        {
            using var process = Start(program, agent);
            try
            {
                return await AskAsync(process, agent, limit.Token).ConfigureAwait(false);
            }
            finally
            {
                Stop(process);
            }
        }
        catch (Exception e) when (e is JsonException or Win32Exception or InvalidOperationException || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            throw new IOException($"No usage from {agent}.", e);
        }
    }

    /// <summary>Looks where programs are, and where the installers of the agents put them.</summary>
    internal static string? Find(AgentKind agent)
    {
        var name = agent.ToString().ToLowerInvariant();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] usual =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"),
            Path.Combine(local, "Programs", "OpenAI", "Codex", "bin"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"),
        ];
        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(f => f.Trim('"'))
            .Concat(usual)
            .Where(Path.IsPathFullyQualified)
            .SelectMany(f => (string[])[Path.Combine(f, name + ".exe"), Path.Combine(f, name + ".cmd")])
            .FirstOrDefault(File.Exists);
    }

    private static string[] ArgumentsOf(AgentKind agent) => agent switch
    {
        // Without the settings of the user, so no hook runs. The lightest model is only a guard: the command uses none.
        AgentKind.Claude => ["-p", "/usage", "--output-format", "json", "--no-session-persistence", "--strict-mcp-config", "--setting-sources", "local", "--model", "haiku"],
        AgentKind.Codex => ["app-server"],
        AgentKind.Copilot => ["--headless", "--stdio", "--no-auto-update", "--log-level", "none"],
        _ => throw new ArgumentOutOfRangeException(nameof(agent), agent, null),
    };

    private Process Start(string program, AgentKind agent)
    {
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var start = new ProcessStartInfo(program, ArgumentsOf(agent))
        {
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardInputEncoding = utf8,
            StandardOutputEncoding = utf8,
            UseShellExecute = false,
            WorkingDirectory = folder,
        };
        start.Environment["DISABLE_AUTOUPDATER"] = "1";
        var process = Process.Start(start) ?? throw new InvalidOperationException("Not started.");
        process.ErrorDataReceived += (_, _) => { };
        process.BeginErrorReadLine();
        return process;
    }

    private static void Stop(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception or AggregateException)
        {
            // It is already over.
        }
    }

    private async Task<IReadOnlyList<AgentLimit>> AskAsync(Process process, AgentKind agent, CancellationToken cancel)
    {
        var (input, output) = (process.StandardInput, process.StandardOutput);
        switch (agent)
        {
            case AgentKind.Claude:
                input.Close();
                return AgentLimit.ReadClaude(await output.ReadToEndAsync(cancel).ConfigureAwait(false), time.GetUtcNow());

            case AgentKind.Codex:
                await SendLineAsync(input, """{"id":1,"method":"initialize","params":{"clientInfo":{"name":"dashy","title":"Dashy","version":"1"},"capabilities":null}}""", cancel).ConfigureAwait(false);
                using (await AnswerAsync(() => ReadLineAsync(output, cancel), 1).ConfigureAwait(false))
                {
                }

                await SendLineAsync(input, """{"method":"initialized"}""", cancel).ConfigureAwait(false);
                await SendLineAsync(input, """{"id":2,"method":"account/rateLimits/read","params":null}""", cancel).ConfigureAwait(false);
                using (var answer = await AnswerAsync(() => ReadLineAsync(output, cancel), 2).ConfigureAwait(false))
                {
                    return AgentLimit.ReadCodex(answer.RootElement.GetProperty("result"));
                }

            default:
                const string Question = """{"jsonrpc":"2.0","id":1,"method":"account.getQuota","params":{}}""";
                await input.WriteAsync($"Content-Length: {Question.Length}\r\n\r\n{Question}".AsMemory(), cancel).ConfigureAwait(false);
                await input.FlushAsync(cancel).ConfigureAwait(false);
                using (var answer = await AnswerAsync(() => ReadMessageAsync(output.BaseStream, cancel), 1).ConfigureAwait(false))
                {
                    return AgentLimit.ReadCopilot(answer.RootElement.GetProperty("result"));
                }
        }
    }

    private static async Task SendLineAsync(StreamWriter input, string message, CancellationToken cancel)
    {
        await input.WriteAsync($"{message}\n".AsMemory(), cancel).ConfigureAwait(false);
        await input.FlushAsync(cancel).ConfigureAwait(false);
    }

    /// <summary>Skips the news that come before the answer.</summary>
    private static async Task<JsonDocument> AnswerAsync(Func<Task<string>> read, int id)
    {
        while (true)
        {
            var message = JsonDocument.Parse(await read().ConfigureAwait(false));
            var root = message.RootElement;
            if (root.ValueKind == JsonValueKind.Object && !root.TryGetProperty("method", out _)
                && root.TryGetProperty("id", out var of) && of.ValueKind == JsonValueKind.Number && of.TryGetInt32(out var number) && number == id)
            {
                if (root.TryGetProperty("result", out _))
                {
                    return message;
                }

                message.Dispose();
                throw new JsonException("The agent refused the question.");
            }

            message.Dispose();
        }
    }

    private static async Task<string> ReadLineAsync(StreamReader output, CancellationToken cancel) =>
        await output.ReadLineAsync(cancel).ConfigureAwait(false) ?? throw new IOException("The agent closed.");

    /// <summary>Reads a message that comes after its length in bytes.</summary>
    internal static async Task<string> ReadMessageAsync(Stream output, CancellationToken cancel)
    {
        const string Length = "Content-Length:";
        var size = 0;
        var line = new StringBuilder();
        var one = new byte[1];
        while (true)
        {
            await output.ReadExactlyAsync(one, cancel).ConfigureAwait(false);
            if (one[0] != '\n')
            {
                line.Append(line.Length < 1024 ? (char)one[0] : throw new IOException("Unknown answer."));
                continue;
            }

            var text = line.ToString().TrimEnd('\r');
            line.Clear();
            if (text.StartsWith(Length, StringComparison.OrdinalIgnoreCase))
            {
                size = int.TryParse(text.AsSpan(Length.Length), NumberStyles.AllowLeadingWhite, CultureInfo.InvariantCulture, out var given) && given is > 0 and <= LongestMessage
                    ? given
                    : throw new IOException("Unknown length.");
            }
            else if (text.Length == 0 && size > 0)
            {
                var message = new byte[size];
                await output.ReadExactlyAsync(message, cancel).ConfigureAwait(false);
                return Encoding.UTF8.GetString(message);
            }
        }
    }
}
