using System.Text.Json;
using KindleDashboard.Json;
using KindleDashboard.Models;
using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class OpenMeteoFixtureTests
{
    [Fact]
    public void Deserialize_OpenMeteoFixture_MapsCurrentAndTomorrow()
    {
        const string json =
            """
            {
              "current": { "temperature_2m": 1.4, "weather_code": 3 },
              "daily": {
                "time": ["2027-01-01", "2027-01-02"],
                "weather_code": [3, 61],
                "temperature_2m_max": [3.1, 4.2],
                "temperature_2m_min": [-1.2, 0.4]
              }
            }
            """;

        var forecast = JsonSerializer.Deserialize(json, SnakeCaseJsonContext.Default.OpenMeteoForecast);
        Assert.NotNull(forecast?.Current);
        Assert.NotNull(forecast.Daily);
        Assert.Equal(1.4, forecast.Current.Temperature2m, 3);
        Assert.Equal("Pochmurno", WeatherCodes.ToPolishLabel(forecast.Current.WeatherCode));
        Assert.Equal("Słaby deszcz", WeatherCodes.ToPolishLabel(forecast.Daily.WeatherCode![1]));
        Assert.Equal(4.2, forecast.Daily.Temperature2mMax![1]);
        Assert.Equal(0.4, forecast.Daily.Temperature2mMin![1]);
    }

    [Fact]
    public void Deserialize_TodoistFixture_ReadsDueAndPriority()
    {
        const string json =
            """
            {
              "results": [
                {
                  "id": "1",
                  "content": "Kupić chleb",
                  "checked": false,
                  "is_deleted": false,
                  "priority": 4,
                  "due": { "date": "2027-01-01", "string": "today" }
                }
              ],
              "next_cursor": null
            }
            """;

        var page = JsonSerializer.Deserialize(json, SnakeCaseJsonContext.Default.TodoistFilterResponse);
        Assert.NotNull(page?.Results);
        Assert.Single(page.Results);
        Assert.Equal("Kupić chleb", page.Results[0].Content);
        Assert.Equal("2027-01-01", page.Results[0].Due?.Date);
        Assert.Equal(4, page.Results[0].Priority);
    }
}
