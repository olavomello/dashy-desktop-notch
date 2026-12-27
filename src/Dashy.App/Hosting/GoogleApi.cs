using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using Dashy.Core.Calendar;

namespace Dashy.App.Hosting;

/// <summary>Google no longer accepts the sign-in: the user removed the access, or it expired.</summary>
internal sealed class SignInExpiredException() : Exception("The sign-in is no longer valid.");

/// <summary>Identifies this app to Google.</summary>
internal sealed record GoogleClient(string Id, string Secret)
{
    /// <summary>Null in builds made without the file, which then cannot sign in (ADR 0009).</summary>
    public static GoogleClient? Load()
    {
        using var file = Assembly.GetExecutingAssembly().GetManifestResourceStream("google-client.json");
        return file is null ? null : Parse(file);
    }

    /// <summary>Reads the file as downloaded from Google.</summary>
    public static GoogleClient? Parse(Stream file)
    {
        using var document = JsonDocument.Parse(file);
        return document.RootElement.TryGetProperty("installed", out var client)
            && client.TryGetProperty("client_id", out var id)
            && client.TryGetProperty("client_secret", out var secret)
                ? new GoogleClient(id.GetString()!, secret.GetString()!)
                : null;
    }
}

/// <summary>The few requests made to Google. Its errors never carry a token.</summary>
internal sealed class GoogleApi : IDisposable
{
    /// <summary>Only reads events, and only of the calendars the user owns.</summary>
    public const string Scope = "https://www.googleapis.com/auth/calendar.events.owned.readonly";

    private const string EventsAddress = "https://www.googleapis.com/calendar/v3/calendars/primary/events";
    private const string TokenAddress = "https://oauth2.googleapis.com/token";
    private const string RevokeAddress = "https://oauth2.googleapis.com/revoke";
    private const int MaxPages = 4;

    private readonly HttpClient _http;

    public GoogleApi(GoogleClient client, HttpMessageHandler handler)
    {
        Client = client;
        _http = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(20),
            MaxResponseContentBufferSize = CalendarDownloader.MaxBytes,
        };
    }

    public GoogleClient Client { get; }

    /// <summary>Exchanges the answer of the browser for a lasting token. Null when the user did not grant the access.</summary>
    public async Task<string?> RedeemAsync(string code, string verifier, string redirect, CancellationToken cancel)
    {
        using var answer = await PostAsync(
            new()
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["code_verifier"] = verifier,
                ["redirect_uri"] = redirect,
            },
            cancel);
        var root = answer.RootElement;
        var hasAccess = root.TryGetProperty("scope", out var scope) && scope.GetString()!.Split(' ').Contains(Scope);
        return hasAccess && root.TryGetProperty("refresh_token", out var token) ? token.GetString() : null;
    }

    /// <exception cref="SignInExpiredException">The user has to sign in again.</exception>
    public async Task<(string Token, TimeSpan Lifetime)> GetAccessAsync(string refreshToken, CancellationToken cancel)
    {
        using var answer = await PostAsync(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = refreshToken }, cancel);
        return (answer.RootElement.GetProperty("access_token").GetString()!, TimeSpan.FromSeconds(answer.RootElement.GetProperty("expires_in").GetInt32()));
    }

    public async Task<GoogleEvents> GetEventsAsync(
        string accessToken, DateTimeOffset from, DateTimeOffset to, TimeZoneInfo zone, CancellationToken cancel)
    {
        var events = new List<CalendarEvent>();
        var skipped = 0;
        string? page = null;
        for (var i = 0; i < MaxPages; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, EventsPage(from, to, page));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await _http.SendAsync(request, cancel);
            response.EnsureSuccessStatusCode();
            var read = GoogleEvents.Parse(await response.Content.ReadAsStringAsync(cancel), zone);
            events.AddRange(read.Events);
            skipped += read.Skipped;
            page = read.NextPage;
            if (page is null)
            {
                break;
            }
        }

        return new GoogleEvents(events, skipped, page);
    }

    /// <summary>Tells Google to forget the access.</summary>
    public async Task RevokeAsync(string refreshToken)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = refreshToken });
        using var response = await _http.PostAsync(RevokeAddress, content);
        if (response.StatusCode != HttpStatusCode.BadRequest)
        {
            // A bad request means the token was no longer valid, which is what was wanted.
            response.EnsureSuccessStatusCode();
        }
    }

    public void Dispose() => _http.Dispose();

    private static Uri EventsPage(DateTimeOffset from, DateTimeOffset to, string? page)
    {
        static string Moment(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

        // Left out on purpose: birthdays and where the user works each day, which are not appointments.
        var query = $"singleEvents=true&orderBy=startTime&maxResults=250&timeMin={Moment(from)}&timeMax={Moment(to)}"
            + "&eventTypes=default&eventTypes=fromGmail&eventTypes=focusTime&eventTypes=outOfOffice"
            + $"&fields={Uri.EscapeDataString(GoogleEvents.Fields)}";
        return new Uri($"{EventsAddress}?{query}{(page is null ? "" : "&pageToken=" + Uri.EscapeDataString(page))}");
    }

    private async Task<JsonDocument> PostAsync(Dictionary<string, string> values, CancellationToken cancel)
    {
        values["client_id"] = Client.Id;
        values["client_secret"] = Client.Secret;
        using var content = new FormUrlEncodedContent(values);
        using var response = await _http.PostAsync(TokenAddress, content, cancel);
        var text = await response.Content.ReadAsStringAsync(cancel);
        if (response.StatusCode == HttpStatusCode.BadRequest && text.Contains("invalid_grant", StringComparison.Ordinal))
        {
            throw new SignInExpiredException();
        }

        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(text);
    }
}
