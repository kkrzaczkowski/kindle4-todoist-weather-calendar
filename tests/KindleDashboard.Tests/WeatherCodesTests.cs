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
}
