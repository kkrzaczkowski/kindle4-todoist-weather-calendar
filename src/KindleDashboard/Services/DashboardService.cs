using KindleDashboard.Configuration;
using KindleDashboard.Models;
using KindleDashboard.Rendering;

namespace KindleDashboard.Services;

internal sealed class DashboardService
{
    private readonly DashboardSettings _settings;
    private readonly WeatherClient _weather;
    private readonly GoogleCalendarClient _calendar;
    private readonly TodoistClient _todoist;
    private readonly DashboardRenderer _renderer;
    private readonly ILogger<DashboardService> _logger;
    private readonly TimedCache<WeatherSection> _weatherCache = new();
    private readonly TimedCache<CalendarSection> _calendarCache = new();
    private readonly TimedCache<TodoistSection> _todoistCache = new();

    public DashboardService(
        DashboardSettings settings,
        WeatherClient weather,
        GoogleCalendarClient calendar,
        TodoistClient todoist,
        DashboardRenderer renderer,
        ILogger<DashboardService> logger)
    {
        _settings = settings;
        _weather = weather;
        _calendar = calendar;
        _todoist = todoist;
        _renderer = renderer;
        _logger = logger;
    }

    public async Task<byte[]> RenderPngAsync(int? batteryPercent, CancellationToken cancellationToken)
    {
        var timeZone = _settings.ResolveTimeZone();
        var utcNow = DateTimeOffset.UtcNow;
        var localNow = TimeZoneInfo.ConvertTime(utcNow, timeZone);
        var ttl = TimeSpan.FromMinutes(_settings.CacheMinutes);

        var weatherTask = _weatherCache.GetAsync(ttl, ct => LoadWeatherAsync(ct), cancellationToken);
        var calendarTask = _calendarCache.GetAsync(ttl, ct => LoadCalendarAsync(utcNow, timeZone, ct), cancellationToken);
        var todoistTask = _todoistCache.GetAsync(ttl, ct => LoadTodoistAsync(localNow, timeZone, ct), cancellationToken);

        await Task.WhenAll(weatherTask, calendarTask, todoistTask).ConfigureAwait(false);

        var snapshot = new DashboardSnapshot
        {
            LocalNow = localNow,
            BatteryPercent = batteryPercent,
            Weather = await weatherTask.ConfigureAwait(false),
            Calendar = await calendarTask.ConfigureAwait(false),
            Tasks = await todoistTask.ConfigureAwait(false)
        };

        return _renderer.Render(snapshot, timeZone);
    }

    private async Task<WeatherSection> LoadWeatherAsync(CancellationToken cancellationToken)
    {
        try
        {
            var weather = await _weather.FetchAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Weather integration succeeded");
            return weather;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Weather fetch failed");
            return WeatherSection.Failed(_settings.WeatherLocationName, "Nie udało się pobrać pogody");
        }
    }

    private async Task<CalendarSection> LoadCalendarAsync(DateTimeOffset utcNow, TimeZoneInfo timeZone, CancellationToken cancellationToken)
    {
        if (!_calendar.HasCredentials)
        {
            _logger.LogInformation("Google Calendar integration skipped because credentials are not configured");
            return CalendarSection.Failed("Brak konfiguracji Google Calendar");
        }

        try
        {
            var events = await _calendar.FetchUpcomingAsync(utcNow, cancellationToken).ConfigureAwait(false);
            var selected = CalendarEventSelector.SelectUpcoming(events, utcNow, timeZone, _settings.GoogleCalendarMaxEvents);
            _logger.LogInformation(
                "Google Calendar integration succeeded. Fetched={FetchedCount} Selected={SelectedCount}",
                events.Count,
                selected.Count);
            return new CalendarSection
            {
                Success = true,
                Events = selected
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Calendar fetch failed");
            var message = ex is InvalidOperationException && ex.Message.Contains("GOOGLE_CALENDAR_IDS", StringComparison.Ordinal)
                ? "Ustaw identyfikatory kalendarzy"
                : "Nie udało się pobrać kalendarza";
            return CalendarSection.Failed(message);
        }
    }

    private async Task<TodoistSection> LoadTodoistAsync(DateTimeOffset localNow, TimeZoneInfo timeZone, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.TodoistApiToken))
        {
            _logger.LogInformation("Todoist integration skipped because TODOIST_API_TOKEN is not configured");
            return TodoistSection.Failed("Brak tokenu Todoist");
        }

        try
        {
            var fetched = await _todoist.FetchDashboardTasksAsync(cancellationToken).ConfigureAwait(false);
            var grouped = TodoistTaskSelector.GroupByDue(fetched.Tasks, localNow, timeZone, fetched.ProjectNames);
            var (past, pastRemaining) = TodoistTaskSelector.Cap(grouped.Past, _settings.VisibleTaskLimit);
            var (today, todayRemaining) = TodoistTaskSelector.Cap(grouped.Today, _settings.VisibleTaskLimit);
            var (future, futureRemaining) = TodoistTaskSelector.Cap(grouped.Future, _settings.VisibleTaskLimit);
            _logger.LogInformation(
                "Todoist integration succeeded. Past={PastCount} Today={TodayCount} Future={FutureCount}",
                past.Count,
                today.Count,
                future.Count);
            return new TodoistSection
            {
                Success = true,
                Past = past,
                Today = today,
                Future = future,
                PastRemaining = pastRemaining,
                TodayRemaining = todayRemaining,
                FutureRemaining = futureRemaining
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Todoist fetch failed");
            return TodoistSection.Failed("Nie udało się pobrać zadań");
        }
    }
}
