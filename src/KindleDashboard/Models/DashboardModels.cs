using System.Text.Json.Serialization;

namespace KindleDashboard.Models;

internal sealed class HealthResponse
{
    public string Status { get; set; } = "ok";
}

internal sealed class DashboardSnapshot
{
    public required DateTimeOffset LocalNow { get; init; }
    public int? BatteryPercent { get; init; }
    public required WeatherSection Weather { get; init; }
    public required CalendarSection Calendar { get; init; }
    public required TodoistSection Tasks { get; init; }
}

internal sealed class WeatherSection
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string LocationName { get; init; } = "Warszawa";
    public double? CurrentTemperatureC { get; init; }
    public string? CurrentCondition { get; init; }
    public double? TodayHighC { get; init; }
    public double? TodayLowC { get; init; }
    public string? TomorrowCondition { get; init; }
    public double? TomorrowHighC { get; init; }
    public double? TomorrowLowC { get; init; }

    public static WeatherSection Failed(string locationName, string error) => new()
    {
        Success = false,
        LocationName = locationName,
        Error = error
    };
}

internal sealed class CalendarSection
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<CalendarEventItem> Events { get; init; } = [];

    public static CalendarSection Failed(string error) => new()
    {
        Success = false,
        Error = error
    };
}

internal sealed class CalendarEventItem
{
    public required string Title { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public bool AllDay { get; init; }
}

internal sealed class TodoistSection
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<TodoistTaskItem> VisibleTasks { get; init; } = [];
    public int RemainingCount { get; init; }

    public static TodoistSection Failed(string error) => new()
    {
        Success = false,
        Error = error
    };
}

internal sealed class TodoistTaskItem
{
    public required string Content { get; init; }
    public required DateOnly DueDate { get; init; }
    public TimeOnly? DueTime { get; init; }
    public int Priority { get; init; }
    public bool Overdue { get; init; }
}

internal sealed class GoogleServiceAccountCredentials
{
    public string? Type { get; set; }
    public string? ClientEmail { get; set; }
    public string? PrivateKey { get; set; }
    public string? PrivateKeyId { get; set; }
    public string? TokenUri { get; set; }
}

internal sealed class GoogleTokenResponse
{
    public string? AccessToken { get; set; }
    public int ExpiresIn { get; set; }
    public string? TokenType { get; set; }
}

internal sealed class GoogleEventsResponse
{
    public List<GoogleEvent>? Items { get; set; }
}

internal sealed class GoogleEvent
{
    public string? Status { get; set; }
    public string? Summary { get; set; }
    public GoogleEventDate? Start { get; set; }
    public GoogleEventDate? End { get; set; }
}

internal sealed class GoogleEventDate
{
    public string? Date { get; set; }
    public string? DateTime { get; set; }
    public string? TimeZone { get; set; }
}

internal sealed class OpenMeteoForecast
{
    public OpenMeteoCurrent? Current { get; set; }
    public OpenMeteoDaily? Daily { get; set; }
}

internal sealed class OpenMeteoCurrent
{
    [JsonPropertyName("temperature_2m")]
    public double Temperature2m { get; set; }

    [JsonPropertyName("weather_code")]
    public int WeatherCode { get; set; }
}

internal sealed class OpenMeteoDaily
{
    public List<string>? Time { get; set; }

    [JsonPropertyName("weather_code")]
    public List<int>? WeatherCode { get; set; }

    [JsonPropertyName("temperature_2m_max")]
    public List<double>? Temperature2mMax { get; set; }

    [JsonPropertyName("temperature_2m_min")]
    public List<double>? Temperature2mMin { get; set; }
}

internal sealed class TodoistFilterResponse
{
    public List<TodoistApiTask>? Results { get; set; }
    public string? NextCursor { get; set; }
}

internal sealed class TodoistApiTask
{
    public string? Id { get; set; }
    public string? Content { get; set; }
    public bool Checked { get; set; }
    public bool IsDeleted { get; set; }
    public int Priority { get; set; }
    public TodoistDue? Due { get; set; }
}

internal sealed class TodoistDue
{
    public string? Date { get; set; }
    public string? Datetime { get; set; }
    public string? Timezone { get; set; }
    public string? String { get; set; }
}
