using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class BatteryParserTests
{
    [Theory]
    [InlineData("85", 85)]
    [InlineData("0", 0)]
    [InlineData("100", 100)]
    [InlineData(" 42 ", 42)]
    public void Parse_ValidInteger_ReturnsValue(string raw, int expected)
    {
        Assert.Equal(expected, BatteryParser.Parse(raw));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("101")]
    [InlineData("85.5")]
    public void Parse_MissingOrInvalid_ReturnsNull(string? raw)
    {
        Assert.Null(BatteryParser.Parse(raw));
    }

    [Fact]
    public void Format_UnknownUsesDash()
    {
        Assert.Equal("85%", BatteryParser.Format(85));
        Assert.Equal("—", BatteryParser.Format(null));
    }
}
