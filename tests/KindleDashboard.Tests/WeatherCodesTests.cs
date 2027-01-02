using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class WeatherCodesTests
{
    [Theory]
    [InlineData(0, "Bezchmurnie")]
    [InlineData(2, "Częściowe zachmurzenie")]
    [InlineData(3, "Pochmurno")]
    [InlineData(61, "Słaby deszcz")]
    [InlineData(71, "Słabe opady śniegu")]
    [InlineData(95, "Burza")]
    [InlineData(1234, "Warunki nieznane")]
    public void ToPolishLabel_MapsWmoCodes(int code, string expected)
    {
        Assert.Equal(expected, WeatherCodes.ToPolishLabel(code));
    }

    [Theory]
    [InlineData(0, "Sun")]
    [InlineData(2, "PartlyCloudy")]
    [InlineData(3, "Cloud")]
    [InlineData(45, "Fog")]
    [InlineData(53, "Drizzle")]
    [InlineData(61, "Rain")]
    [InlineData(71, "Snow")]
    [InlineData(95, "Storm")]
    [InlineData(1234, "Fallback")]
    public void ToIcon_MapsMainConditions(int code, string expected)
    {
        Assert.Equal(expected, WeatherCodes.ToIcon(code).ToString());
    }
}
