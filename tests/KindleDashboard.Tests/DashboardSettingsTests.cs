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
        Assert.False(settings.ApplicationInsightsEnabled);
        Assert.Null(settings.ApplicationInsightsConnectionString);
    }

    [Fact]
    public void FromEnvironment_ReadsApplicationInsightsConnectionString()
    {
        const string variable = "APPLICATIONINSIGHTS_CONNECTION_STRING";
        var previous = Environment.GetEnvironmentVariable(variable);
        try
        {
            Environment.SetEnvironmentVariable(variable, "InstrumentationKey=test-key;IngestionEndpoint=https://example.invalid/");
            var settings = DashboardSettings.FromEnvironment();
            Assert.True(settings.ApplicationInsightsEnabled);
            Assert.Equal(
                "InstrumentationKey=test-key;IngestionEndpoint=https://example.invalid/",
                settings.ApplicationInsightsConnectionString);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, previous);
        }
    }

    [Fact]
    public void FromEnvironment_TreatsBlankApplicationInsightsConnectionStringAsDisabled()
    {
        const string variable = "APPLICATIONINSIGHTS_CONNECTION_STRING";
        var previous = Environment.GetEnvironmentVariable(variable);
        try
        {
            Environment.SetEnvironmentVariable(variable, "   ");
            var settings = DashboardSettings.FromEnvironment();
            Assert.False(settings.ApplicationInsightsEnabled);
            Assert.Null(settings.ApplicationInsightsConnectionString);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, previous);
        }
    }
}
