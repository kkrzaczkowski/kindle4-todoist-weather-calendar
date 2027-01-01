using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class PolishDateFormatterTests
{
    [Fact]
    public void FormatLongDate_UsesPolishWeekdayAndGenitiveMonth()
    {
        var date = new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.FromHours(1));
        Assert.Equal("piątek, 1 stycznia 2027", PolishDateFormatter.FormatLongDate(date));
    }

    [Theory]
    [InlineData(2027, 1, 1, "piątek, 1 stycznia 2027")]
    [InlineData(2026, 12, 31, "czwartek, 31 grudnia 2026")]
    [InlineData(2027, 5, 3, "poniedziałek, 3 maja 2027")]
    [InlineData(2027, 9, 15, "środa, 15 września 2027")]
    public void FormatLongDate_CoversPolishDiacritics(int year, int month, int day, string expected)
    {
        var date = new DateTimeOffset(year, month, day, 8, 0, 0, TimeSpan.FromHours(1));
        Assert.Equal(expected, PolishDateFormatter.FormatLongDate(date));
    }

    [Fact]
    public void HeaderFormats_UseCapitalizedWeekdayAndNumericCalendarDate()
    {
        var date = new DateTimeOffset(2026, 6, 28, 12, 0, 0, TimeSpan.FromHours(2));
        Assert.Equal("Niedziela", PolishDateFormatter.FormatWeekday(date));
        Assert.Equal("28 czerwca 2026", PolishDateFormatter.FormatDayMonthYear(date));
        Assert.Equal("2027.01.01", PolishDateFormatter.FormatCalendarHeader(new DateOnly(2027, 1, 1)));
    }
}
