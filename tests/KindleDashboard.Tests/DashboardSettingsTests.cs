using KindleDashboard.Configuration;

namespace KindleDashboard.Tests;

public class DashboardSettingsTests
{
    [Fact]
    public void Defaults_UseRaciborzAndWarsawTimezone()
    {
        var settings = new DashboardSettings();
        Assert.Equal(50.0919, settings.WeatherLatitude);
        Assert.Equal(18.2193, settings.WeatherLongitude);
        Assert.Equal("Racibórz", settings.WeatherLocationName);
        Assert.Equal("Europe/Warsaw", settings.TimeZoneId);
        Assert.Equal(50.0919, DashboardSettings.DefaultLatitude);
        Assert.Equal(18.2193, DashboardSettings.DefaultLongitude);
        Assert.Equal("Racibórz", DashboardSettings.DefaultLocationName);
    }
}
