using System.Net.Http.Headers;
using System.Text.Json;
using KindleDashboard.Configuration;
using KindleDashboard.Json;
using KindleDashboard.Models;

namespace KindleDashboard.Services;

internal sealed class GoogleCalendarClient
{
    private readonly HttpClient _http;
    private readonly DashboardSettings _settings;
    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _tokenExpiresAt = DateTimeOffset.MinValue;

    public GoogleCalendarClient(HttpClient http, DashboardSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public bool HasCredentials => !string.IsNullOrWhiteSpace(_settings.GoogleCredentialsJson);

    public async Task<IReadOnlyList<GoogleEvent>> FetchUpcomingAsync(DateTimeOffset utcNow, CancellationToken cancellationToken)
    {
        if (!HasCredentials)
        {
            throw new InvalidOperationException("missing-credentials");
        }

        var credentials = GoogleJwt.ParseCredentials(_settings.GoogleCredentialsJson!);
        var token = await GetAccessTokenAsync(credentials, utcNow, cancellationToken).ConfigureAwait(false);
        var calendarIds = _settings.GoogleCalendarIds.Count > 0
            ? _settings.GoogleCalendarIds
            : ["primary"];

        var events = new List<GoogleEvent>();
        Exception? lastError = null;
        var anySuccess = false;

        foreach (var calendarId in calendarIds)
        {
            try
            {
                var page = await FetchCalendarAsync(calendarId, token, utcNow, cancellationToken).ConfigureAwait(false);
                anySuccess = true;
                if (page.Items is { Count: > 0 })
                {
                    events.AddRange(page.Items);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                lastError = ex;
            }
        }

        if (!anySuccess)
        {
            if (_settings.GoogleCalendarIds.Count == 0)
            {
                throw new InvalidOperationException(
                    "Kalendarz primary niedostępny. Ustaw GOOGLE_CALENDAR_IDS i udostępnij kalendarze kontu usługi.");
            }

            throw lastError ?? new InvalidOperationException("Nie udało się pobrać kalendarza.");
        }

        return events;
    }

    private async Task<GoogleEventsResponse> FetchCalendarAsync(
        string calendarId,
        string accessToken,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var timeMin = Uri.EscapeDataString(utcNow.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"));
        var encodedId = Uri.EscapeDataString(calendarId);
        var url =
            $"https://www.googleapis.com/calendar/v3/calendars/{encodedId}/events" +
            $"?singleEvents=true&orderBy=startTime&maxResults=25&timeMin={timeMin}" +
            $"&timeZone={Uri.EscapeDataString(_settings.TimeZoneId)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await JsonSerializer.DeserializeAsync(stream, CamelCaseJsonContext.Default.GoogleEventsResponse, cancellationToken)
            .ConfigureAwait(false)
            ?? new GoogleEventsResponse();
    }

    private async Task<string> GetAccessTokenAsync(
        GoogleServiceAccountCredentials credentials,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        if (_accessToken is not null && utcNow < _tokenExpiresAt)
        {
            return _accessToken;
        }

        await _tokenGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_accessToken is not null && utcNow < _tokenExpiresAt)
            {
                return _accessToken;
            }

            var assertion = GoogleJwt.CreateAssertion(credentials, utcNow);
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = assertion
            });

            var tokenUri = string.IsNullOrWhiteSpace(credentials.TokenUri)
                ? "https://oauth2.googleapis.com/token"
                : credentials.TokenUri;
            using var response = await _http.PostAsync(tokenUri, content, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var token = await JsonSerializer.DeserializeAsync(stream, SnakeCaseJsonContext.Default.GoogleTokenResponse, cancellationToken)
                .ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(token?.AccessToken))
            {
                throw new InvalidOperationException("Google nie zwrócił tokenu dostępu.");
            }

            var lifetime = token.ExpiresIn > 120 ? token.ExpiresIn - 60 : Math.Max(token.ExpiresIn, 30);
            _accessToken = token.AccessToken;
            _tokenExpiresAt = utcNow.AddSeconds(lifetime);
            return _accessToken;
        }
        finally
        {
            _tokenGate.Release();
        }
    }
}
