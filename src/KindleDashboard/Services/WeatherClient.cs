using System.Globalization;
using System.Text.Json;
using KindleDashboard.Configuration;
using KindleDashboard.Json;
using KindleDashboard.Models;

namespace KindleDashboard.Services;

internal sealed class WeatherClient
{
    private readonly HttpClient _http;
    private readonly DashboardSettings _settings;
    private readonly ILogger<WeatherClient> _logger;

    public WeatherClient(HttpClient http, DashboardSettings settings, ILogger<WeatherClient> logger)
    {
        _http = http;
        _settings = settings;
        _logger = logger;
    }

    public async Task<WeatherSection> FetchAsync(CancellationToken cancellationToken)
    {
        var lat = _settings.WeatherLatitude.ToString(CultureInfo.InvariantCulture);
        var lon = _settings.WeatherLongitude.ToString(CultureInfo.InvariantCulture);
        var tz = Uri.EscapeDataString(_settings.TimeZoneId);
        var url =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,sunrise,sunset" +
            $"&timezone={tz}&forecast_days=2";

        _logger.LogInformation(
            "Calling weather API Open-Meteo for {Latitude},{Longitude} timezone {TimeZone}",
            lat,
            lon,
            _settings.TimeZoneId);

        using var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Weather API Open-Meteo returned HTTP {StatusCode}", (int)response.StatusCode);
            response.EnsureSuccessStatusCode();
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var forecast = await JsonSerializer.DeserializeAsync(stream, SnakeCaseJsonContext.Default.OpenMeteoForecast, cancellationToken)
            .ConfigureAwait(false);

        WeatherSection section;
        try
        {
            section = WeatherForecastMapper.Map(forecast, _settings.WeatherLocationName);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Weather API Open-Meteo returned an incomplete forecast");
            throw;
        }

        _logger.LogInformation(
            "Weather API Open-Meteo succeeded with HTTP {StatusCode}. Today={TodayCondition} Tomorrow={TomorrowCondition}",
            (int)response.StatusCode,
            section.Today.Condition,
            section.Tomorrow.Condition);
        return section;
    }
}

internal static class WeatherForecastMapper
{
    public static WeatherSection Map(OpenMeteoForecast? forecast, string locationName)
    {
        if (forecast?.Daily?.Temperature2mMax is null || forecast.Daily.Temperature2mMin is null
            || forecast.Daily.WeatherCode is null || forecast.Daily.Temperature2mMax.Count < 2
            || forecast.Daily.Temperature2mMin.Count < 2 || forecast.Daily.WeatherCode.Count < 2)
        {
            throw new InvalidOperationException("Niepełna odpowiedź Open-Meteo.");
        }

        return new WeatherSection
        {
            Success = true,
            LocationName = locationName,
            Today = MapDay(forecast.Daily, 0),
            Tomorrow = MapDay(forecast.Daily, 1),
            Sunrise = FormatSunTime(forecast.Daily.Sunrise, 0),
            Sunset = FormatSunTime(forecast.Daily.Sunset, 0)
        };
    }

    private static WeatherDay MapDay(OpenMeteoDaily daily, int index)
    {
        int? precip = null;
        if (daily.PrecipitationProbabilityMax is { Count: > 0 } values && index < values.Count)
        {
            precip = values[index];
        }

        var code = daily.WeatherCode![index];
        return new WeatherDay
        {
            WeatherCode = code,
            Condition = WeatherCodes.ToPolishLabel(code),
            HighC = daily.Temperature2mMax![index],
            LowC = daily.Temperature2mMin![index],
            PrecipitationProbability = precip
        };
    }

    internal static string? FormatSunTime(IReadOnlyList<string>? values, int index)
    {
        if (values is null || index >= values.Count || string.IsNullOrWhiteSpace(values[index]))
        {
            return null;
        }

        var raw = values[index].Trim();
        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        var tIndex = raw.IndexOf('T');
        if (tIndex >= 0 && raw.Length >= tIndex + 6)
        {
            return raw.Substring(tIndex + 1, 5);
        }

        return null;
    }
}
