using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Dashy.App.Hosting;

/// <summary>Signs in through the browser of the user. The app never sees the password.</summary>
internal static class GoogleSignIn
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

    /// <summary>Returns a lasting token, or null when the user refused or did not grant the access.</summary>
    /// <param name="openPage">Opens the browser. False when it could not.</param>
    /// <exception cref="OperationCanceledException">Cancelled, or the user took too long.</exception>
    public static async Task<string?> RunAsync(GoogleApi google, Func<Uri, bool> openPage, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(Limit);
        var (state, verifier) = (RandomText(), RandomText());
        var redirect = $"http://127.0.0.1:{FreePort()}/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(redirect);
        listener.Start();
        if (!openPage(PageFor(google.Client.Id, redirect, state, verifier)))
        {
            throw new InvalidOperationException("The browser did not open.");
        }

        var code = await WaitForCodeAsync(listener, state, limit.Token);
        return code is null ? null : await google.RedeemAsync(code, verifier, redirect, limit.Token);
    }

    private static Uri PageFor(string clientId, string redirect, string state, string verifier)
    {
        var challenge = Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        return new Uri("https://accounts.google.com/o/oauth2/v2/auth?response_type=code&code_challenge_method=S256&access_type=offline"
            + $"&prompt={Uri.EscapeDataString("select_account consent")}"
            + $"&client_id={Uri.EscapeDataString(clientId)}&redirect_uri={Uri.EscapeDataString(redirect)}"
            + $"&scope={Uri.EscapeDataString(GoogleApi.Scope)}&state={state}&code_challenge={challenge}");
    }

    private static async Task<string?> WaitForCodeAsync(HttpListener listener, string state, CancellationToken cancel)
    {
        using var stop = cancel.Register(listener.Abort);
        while (true)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception e) when (cancel.IsCancellationRequested && e is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                throw new OperationCanceledException(cancel);
            }

            // Any page or program can call this address. Only the answer to this very request counts.
            var query = context.Request.QueryString;
            var isAnswer = query["state"] is { } answered
                && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(answered), Encoding.UTF8.GetBytes(state));
            var code = isAnswer ? query["code"] : null;
            await ReplyAsync(context.Response, isAnswer, code is not null);
            if (isAnswer)
            {
                return code;
            }
        }
    }

    private static async Task ReplyAsync(HttpListenerResponse response, bool isAnswer, bool hasCode)
    {
        try
        {
            response.StatusCode = isAnswer ? 200 : 404;
            response.ContentType = "text/html; charset=utf-8";
            response.Headers["Cache-Control"] = "no-store";
            response.Headers["Referrer-Policy"] = "no-referrer";
            var text = !isAnswer ? "" : hasCode ? Strings.SignInPageDone : Strings.SignInPageRefused;
            await response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(
                "<!doctype html><html lang=\"pt-BR\"><meta charset=\"utf-8\"><title>Dashy</title>"
                + "<body style=\"margin:0;height:100vh;display:grid;place-items:center;background:#121212;color:#fff;font:20px 'Segoe UI',sans-serif\">"
                + $"<p>{text}</p></body></html>"));
            response.Close();
        }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException)
        {
            // The browser closed the page before reading it. The answer already arrived.
        }
    }

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private static string RandomText() => Encode(RandomNumberGenerator.GetBytes(32));

    private static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
