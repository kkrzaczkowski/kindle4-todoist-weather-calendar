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

    public WeatherClient(HttpClient http, DashboardSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public async Task<WeatherSection> FetchAsync(CancellationToken cancellationToken)
    {
        var lat = _settings.WeatherLatitude.ToString(CultureInfo.InvariantCulture);
        var lon = _settings.WeatherLongitude.ToString(CultureInfo.InvariantCulture);
        var tz = Uri.EscapeDataString(_settings.TimeZoneId);
        var url =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,weather_code" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min" +
            $"&timezone={tz}&forecast_days=2";

        using var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var forecast = await JsonSerializer.DeserializeAsync(stream, SnakeCaseJsonContext.Default.OpenMeteoForecast, cancellationToken)
            .ConfigureAwait(false);

        if (forecast?.Current is null || forecast.Daily?.Temperature2mMax is null || forecast.Daily.Temperature2mMin is null
            || forecast.Daily.WeatherCode is null || forecast.Daily.Temperature2mMax.Count < 2
            || forecast.Daily.Temperature2mMin.Count < 2 || forecast.Daily.WeatherCode.Count < 2)
        {
            throw new InvalidOperationException("Niepełna odpowiedź Open-Meteo.");
        }

        return new WeatherSection
        {
            Success = true,
            LocationName = _settings.WeatherLocationName,
            CurrentTemperatureC = forecast.Current.Temperature2m,
            CurrentCondition = WeatherCodes.ToPolishLabel(forecast.Current.WeatherCode),
            TodayHighC = forecast.Daily.Temperature2mMax[0],
            TodayLowC = forecast.Daily.Temperature2mMin[0],
            TomorrowCondition = WeatherCodes.ToPolishLabel(forecast.Daily.WeatherCode[1]),
            TomorrowHighC = forecast.Daily.Temperature2mMax[1],
            TomorrowLowC = forecast.Daily.Temperature2mMin[1]
        };
    }
}
