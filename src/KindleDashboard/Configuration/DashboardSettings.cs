using System.Globalization;

namespace KindleDashboard.Configuration;

internal sealed class DashboardSettings
{
    public const double DefaultLatitude = 50.0919;
    public const double DefaultLongitude = 18.2193;
    public const string DefaultLocationName = "Racibórz";

    public int Port { get; init; } = 8080;
    public string TimeZoneId { get; init; } = "Europe/Warsaw";
    public double WeatherLatitude { get; init; } = DefaultLatitude;
    public double WeatherLongitude { get; init; } = DefaultLongitude;
    public string WeatherLocationName { get; init; } = DefaultLocationName;
    public string? GoogleCredentialsJson { get; init; }
    public IReadOnlyList<string> GoogleCalendarIds { get; init; } = [];
    public int GoogleCalendarMaxEvents { get; init; } = 6;
    public string? TodoistApiToken { get; init; }
    public int CacheMinutes { get; init; } = 10;
    public int VisibleTaskLimit { get; init; } = 6;
    public string? ApplicationInsightsConnectionString { get; init; }

    public bool ApplicationInsightsEnabled
        => !string.IsNullOrWhiteSpace(ApplicationInsightsConnectionString);

    public TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public static DashboardSettings FromEnvironment()
    {
        var credentialsJson = FirstNonEmpty(Environment.GetEnvironmentVariable("GOOGLE_CALENDAR_CREDENTIALS_JSON"));
        if (credentialsJson is null)
        {
            var credentialsFile = FirstNonEmpty(Environment.GetEnvironmentVariable("GOOGLE_CALENDAR_CREDENTIALS_FILE"));
            if (credentialsFile is not null && File.Exists(credentialsFile))
            {
                credentialsJson = File.ReadAllText(credentialsFile);
            }
        }

        var calendarIds = ParseCalendarIds(Environment.GetEnvironmentVariable("GOOGLE_CALENDAR_IDS"));

        return new DashboardSettings
        {
            Port = ParseInt(Environment.GetEnvironmentVariable("DASHBOARD_PORT"), 8080, min: 1, max: 65535),
            TimeZoneId = FirstNonEmpty(Environment.GetEnvironmentVariable("DASHBOARD_TIMEZONE")) ?? "Europe/Warsaw",
            WeatherLatitude = ParseDouble(Environment.GetEnvironmentVariable("WEATHER_LATITUDE"), DefaultLatitude),
            WeatherLongitude = ParseDouble(Environment.GetEnvironmentVariable("WEATHER_LONGITUDE"), DefaultLongitude),
            WeatherLocationName = FirstNonEmpty(Environment.GetEnvironmentVariable("WEATHER_LOCATION_NAME")) ?? DefaultLocationName,
            GoogleCredentialsJson = credentialsJson,
            GoogleCalendarIds = calendarIds,
            GoogleCalendarMaxEvents = ParseInt(Environment.GetEnvironmentVariable("GOOGLE_CALENDAR_MAX_EVENTS"), 6, min: 1, max: 20),
            TodoistApiToken = FirstNonEmpty(Environment.GetEnvironmentVariable("TODOIST_API_TOKEN")),
            CacheMinutes = ParseInt(Environment.GetEnvironmentVariable("CACHE_MINUTES"), 10, min: 0, max: 180),
            ApplicationInsightsConnectionString = FirstNonEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING"))
        };
    }

    private static IReadOnlyList<string> ParseCalendarIds(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        return raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(id => id.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static string? FirstNonEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int ParseInt(string? raw, int fallback, int min, int max)
    {
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return fallback;
        }

        return Math.Clamp(value, min, max);
    }

    private static double ParseDouble(string? raw, double fallback)
    {
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return fallback;
        }

        return value;
    }
}
