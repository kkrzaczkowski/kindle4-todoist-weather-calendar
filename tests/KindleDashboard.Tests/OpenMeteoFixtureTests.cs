using System.Text.Json;
using KindleDashboard.Configuration;
using KindleDashboard.Json;
using KindleDashboard.Models;
using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class OpenMeteoFixtureTests
{
    [Fact]
    public void Deserialize_OpenMeteoFixture_MapsPrecipitationAndSunTimes()
    {
        const string json =
            """
            {
              "daily": {
                "time": ["2027-01-01", "2027-01-02"],
                "weather_code": [3, 61],
                "temperature_2m_max": [3.1, 4.2],
                "temperature_2m_min": [-1.2, 0.4],
                "precipitation_probability_max": [2, 40],
                "sunrise": ["2027-01-01T07:45", "2027-01-02T07:45"],
                "sunset": ["2027-01-01T15:32", "2027-01-02T15:33"]
              }
            }
            """;

        var forecast = JsonSerializer.Deserialize(json, SnakeCaseJsonContext.Default.OpenMeteoForecast);
        var weather = WeatherForecastMapper.Map(forecast, DashboardSettings.DefaultLocationName);

        Assert.True(weather.Success);
        Assert.Equal("Racibórz", weather.LocationName);
        Assert.Equal("Pochmurno", weather.Today.Condition);
        Assert.Equal("Słaby deszcz", weather.Tomorrow.Condition);
        Assert.Equal(3.1, weather.Today.HighC);
        Assert.Equal(-1.2, weather.Today.LowC);
        Assert.Equal(2, weather.Today.PrecipitationProbability);
        Assert.Equal(40, weather.Tomorrow.PrecipitationProbability);
        Assert.Equal("07:45", weather.Sunrise);
        Assert.Equal("15:32", weather.Sunset);
        Assert.Equal(4.2, weather.Tomorrow.HighC);
        Assert.Equal(0.4, weather.Tomorrow.LowC);
    }

    [Fact]
    public void Deserialize_TodoistFixture_ReadsDuePriorityAndProject()
    {
        const string json =
            """
            {
              "results": [
                {
                  "id": "1",
                  "content": "Kupić chleb",
                  "project_id": "abc",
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
        Assert.Equal("abc", page.Results[0].ProjectId);
        Assert.Equal("2027-01-01", page.Results[0].Due?.Date);
        Assert.Equal(4, page.Results[0].Priority);
    }
}
