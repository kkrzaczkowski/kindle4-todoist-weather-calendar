namespace KindleDashboard.Services;

internal static class PolishDateFormatter
{
    private static readonly string[] Weekdays =
    [
        "niedziela",
        "poniedziałek",
        "wtorek",
        "środa",
        "czwartek",
        "piątek",
        "sobota"
    ];

    private static readonly string[] MonthsGenitive =
    [
        "stycznia",
        "lutego",
        "marca",
        "kwietnia",
        "maja",
        "czerwca",
        "lipca",
        "sierpnia",
        "września",
        "października",
        "listopada",
        "grudnia"
    ];

    public static string FormatLongDate(DateTimeOffset localNow)
    {
        var weekday = Weekdays[(int)localNow.DayOfWeek];
        var month = MonthsGenitive[localNow.Month - 1];
        return $"{weekday}, {localNow.Day} {month} {localNow.Year}";
    }

    public static string FormatWeekday(DateTimeOffset localNow)
    {
        var weekday = Weekdays[(int)localNow.DayOfWeek];
        return char.ToUpperInvariant(weekday[0]) + weekday[1..];
    }

    public static string FormatDayMonthYear(DateTimeOffset localNow)
        => $"{localNow.Day} {MonthsGenitive[localNow.Month - 1]} {localNow.Year}";

    public static string FormatCalendarHeader(DateOnly date)
        => $"{date.Year:D4}.{date.Month:D2}.{date.Day:D2}";

    public static string FormatShortDate(DateOnly date)
        => $"{date.Day} {MonthsGenitive[date.Month - 1]}";

    public static string FormatTime(TimeOnly time)
        => time.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    public static string FormatEventWhen(CalendarEventDisplay display)
    {
        if (display.AllDay)
        {
            return display.StartDate == display.Today
                ? "cały dzień"
                : $"{FormatShortDate(display.StartDate)}, cały dzień";
        }

        var time = FormatTime(display.StartTime);
        return display.StartDate == display.Today
            ? time
            : $"{FormatShortDate(display.StartDate)} {time}";
    }
}

internal readonly record struct CalendarEventDisplay(
    DateOnly Today,
    DateOnly StartDate,
    TimeOnly StartTime,
    bool AllDay);
