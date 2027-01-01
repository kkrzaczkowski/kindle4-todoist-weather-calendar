using System.Net.Http.Headers;
using System.Text.Json;
using KindleDashboard.Configuration;
using KindleDashboard.Json;
using KindleDashboard.Models;

namespace KindleDashboard.Services;

internal sealed class TodoistClient
{
    private readonly HttpClient _http;
    private readonly DashboardSettings _settings;

    public TodoistClient(HttpClient http, DashboardSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public async Task<IReadOnlyList<TodoistApiTask>> FetchTodayAndOverdueAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.TodoistApiToken))
        {
            throw new InvalidOperationException("missing-token");
        }

        var tasks = new List<TodoistApiTask>();
        string? cursor = null;

        do
        {
            var url = "https://api.todoist.com/api/v1/tasks/filter?query=" + Uri.EscapeDataString("today | overdue") + "&limit=200";
            if (!string.IsNullOrWhiteSpace(cursor))
            {
                url += "&cursor=" + Uri.EscapeDataString(cursor);
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.TodoistApiToken);
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var page = await JsonSerializer.DeserializeAsync(stream, SnakeCaseJsonContext.Default.TodoistFilterResponse, cancellationToken)
                .ConfigureAwait(false);

            if (page?.Results is { Count: > 0 })
            {
                tasks.AddRange(page.Results);
            }

            cursor = page?.NextCursor;
        }
        while (!string.IsNullOrWhiteSpace(cursor) && tasks.Count < 1000);

        return tasks;
    }
}
