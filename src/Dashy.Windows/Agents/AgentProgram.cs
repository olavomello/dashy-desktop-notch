using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Dashy.Core.Agents;

namespace Dashy.Windows.Agents;

/// <summary>The running program of an agent, spoken to through its input and output. Disposing it closes the program.</summary>
internal sealed class AgentProgram : IDisposable
{
    private const int LongestMessage = 4 * 1024 * 1024;
    private const int LongestHeader = 1024;

    private readonly Process _process;
    private readonly bool _hasLengths;

    /// <param name="folder">Where it runs. It must find no project there.</param>
    /// <exception cref="Win32Exception">It could not be started.</exception>
    public AgentProgram(string program, AgentKind agent, IEnumerable<string> arguments, string folder)
    {
        _hasLengths = agent == AgentKind.Copilot;
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var start = new ProcessStartInfo(program, arguments)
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
        start.Environment[AgentHooks.QuietVariable] = "1";
        _process = Process.Start(start) ?? throw new InvalidOperationException("Not started.");
        _process.ErrorDataReceived += (_, _) => { };
        _process.BeginErrorReadLine();
    }

    /// <summary>Looks where programs are, and where the installers of the agents put them. Null when it is not here.</summary>
    public static string? Find(AgentKind agent)
    {
        var name = agent.ToString().ToLowerInvariant();
        string[] usual =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "OpenAI", "Codex", "bin"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"),
        ];
        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(f => f.Trim('"'))
            .Concat(usual)
            .Where(Path.IsPathFullyQualified)
            .SelectMany(f => (string[])[Path.Combine(f, name + ".exe"), Path.Combine(f, name + ".cmd")])
            .FirstOrDefault(File.Exists);
    }

    public async Task SendAsync(object message, CancellationToken cancel)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(message);
        var stream = _process.StandardInput.BaseStream;
        await stream.WriteAsync(_hasLengths ? Encoding.ASCII.GetBytes($"Content-Length: {json.Length}\r\n\r\n") : [], cancel).ConfigureAwait(false);
        await stream.WriteAsync(json, cancel).ConfigureAwait(false);
        await stream.WriteAsync(_hasLengths ? [] : "\n"u8.ToArray(), cancel).ConfigureAwait(false);
        await stream.FlushAsync(cancel).ConfigureAwait(false);
    }

    /// <summary>Tells the program that nothing else comes.</summary>
    public void EndInput() => _process.StandardInput.Close();

    public Task<string> ReadAllAsync(CancellationToken cancel) => _process.StandardOutput.ReadToEndAsync(cancel);

    /// <exception cref="IOException">The program closed.</exception>
    public async Task<JsonDocument> ReadAsync(CancellationToken cancel) => JsonDocument.Parse(_hasLengths
        ? await ReadMessageAsync(_process.StandardOutput.BaseStream, cancel).ConfigureAwait(false)
        : await _process.StandardOutput.ReadLineAsync(cancel).ConfigureAwait(false) ?? throw new IOException("The agent closed."));

    /// <summary>Asks and returns the <c>result</c>, skipping the news that come before it.</summary>
    /// <exception cref="JsonException">The agent refused.</exception>
    public async Task<JsonElement> AskAsync(int id, string method, object? about, CancellationToken cancel)
    {
        await SendAsync(new { jsonrpc = "2.0", id, method, @params = about }, cancel).ConfigureAwait(false);
        while (true)
        {
            using var message = await ReadAsync(cancel).ConfigureAwait(false);
            var root = message.RootElement;
            if (root.ValueKind == JsonValueKind.Object && !root.TryGetProperty("method", out _)
                && root.TryGetProperty("id", out var of) && of.ValueKind == JsonValueKind.Number && of.TryGetInt32(out var number) && number == id)
            {
                return root.TryGetProperty("result", out var result) ? result.Clone() : throw new JsonException($"The agent refused {method}.");
            }
        }
    }

    /// <summary>The greeting of Codex, needed before any question.</summary>
    public async Task GreetAsync(CancellationToken cancel)
    {
        _ = await AskAsync(1, "initialize", new { clientInfo = new { name = "dashy", title = "Dashy", version = "1" } }, cancel).ConfigureAwait(false);
        await SendAsync(new { method = "initialized" }, cancel).ConfigureAwait(false);
    }

    public void Dispose()
    {
        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception or AggregateException)
        {
            // It is already over.
        }

        _process.Dispose();
    }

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
                line.Append(line.Length < LongestHeader ? (char)one[0] : throw new IOException("Unknown answer."));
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
