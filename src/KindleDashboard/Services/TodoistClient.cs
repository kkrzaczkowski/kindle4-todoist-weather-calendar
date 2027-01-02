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
    private readonly ILogger<TodoistClient> _logger;

    public TodoistClient(HttpClient http, DashboardSettings settings, ILogger<TodoistClient> logger)
    {
        _http = http;
        _settings = settings;
        _logger = logger;
    }

    public async Task<TodoistFetchResult> FetchDashboardTasksAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.TodoistApiToken))
        {
            throw new InvalidOperationException("missing-token");
        }

        _logger.LogInformation("Starting Todoist integration");
        var tasks = await FetchFilteredTasksAsync("overdue | today | 14 days", cancellationToken).ConfigureAwait(false);
        var projects = await FetchProjectsAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Todoist integration finished. Tasks={TaskCount} Projects={ProjectCount}",
            tasks.Count,
            projects.Count);
        return new TodoistFetchResult(tasks, projects);
    }

    private async Task<IReadOnlyList<TodoistApiTask>> FetchFilteredTasksAsync(string query, CancellationToken cancellationToken)
    {
        var tasks = new List<TodoistApiTask>();
        string? cursor = null;
        var pages = 0;

        do
        {
            var url = "https://api.todoist.com/api/v1/tasks/filter?query=" + Uri.EscapeDataString(query) + "&limit=200";
            if (!string.IsNullOrWhiteSpace(cursor))
            {
                url += "&cursor=" + Uri.EscapeDataString(cursor);
            }

            pages++;
            _logger.LogInformation("Calling Todoist tasks API page {Page}", pages);
            using var request = CreateRequest(url);
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Todoist tasks API returned HTTP {StatusCode}", (int)response.StatusCode);
                response.EnsureSuccessStatusCode();
            }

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

        _logger.LogInformation("Todoist tasks API succeeded. Pages={PageCount} Tasks={TaskCount}", pages, tasks.Count);
        return tasks;
    }

    private async Task<IReadOnlyDictionary<string, string>> FetchProjectsAsync(CancellationToken cancellationToken)
    {
        var projects = new Dictionary<string, string>(StringComparer.Ordinal);
        string? cursor = null;
        var pages = 0;

        do
        {
            var url = "https://api.todoist.com/api/v1/projects?limit=200";
            if (!string.IsNullOrWhiteSpace(cursor))
            {
                url += "&cursor=" + Uri.EscapeDataString(cursor);
            }

            pages++;
            _logger.LogInformation("Calling Todoist projects API page {Page}", pages);
            using var request = CreateRequest(url);
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Todoist projects API returned HTTP {StatusCode}. Continuing without project names",
                    (int)response.StatusCode);
                return projects;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var page = await JsonSerializer.DeserializeAsync(stream, SnakeCaseJsonContext.Default.TodoistProjectsResponse, cancellationToken)
                .ConfigureAwait(false);

            if (page?.Results is { Count: > 0 })
            {
                foreach (var project in page.Results)
                {
                    if (!string.IsNullOrWhiteSpace(project.Id) && !string.IsNullOrWhiteSpace(project.Name))
                    {
                        projects[project.Id] = project.Name.Trim();
                    }
                }
            }

            cursor = page?.NextCursor;
        }
        while (!string.IsNullOrWhiteSpace(cursor) && projects.Count < 1000);

        _logger.LogInformation("Todoist projects API succeeded. Pages={PageCount} Projects={ProjectCount}", pages, projects.Count);
        return projects;
    }

    private HttpRequestMessage CreateRequest(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.TodoistApiToken);
        return request;
    }
}

internal sealed record TodoistFetchResult(
    IReadOnlyList<TodoistApiTask> Tasks,
    IReadOnlyDictionary<string, string> ProjectNames);
