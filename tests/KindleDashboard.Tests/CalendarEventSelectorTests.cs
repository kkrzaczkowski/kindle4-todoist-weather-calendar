using KindleDashboard.Models;
using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class CalendarEventSelectorTests
{
    private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");

    [Fact]
    public void SelectUpcoming_TakesNextEventsRegardlessOfDay()
    {
        var now = new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.FromHours(1));
        var events = new[]
        {
            Event("past", "2027-01-01T08:00:00+01:00", "2027-01-01T09:00:00+01:00"),
            Event("now-running", "2027-01-01T09:30:00+01:00", "2027-01-01T10:30:00+01:00"),
            Event("later-today", "2027-01-01T18:00:00+01:00", "2027-01-01T19:00:00+01:00"),
            Event("tomorrow", "2027-01-02T09:00:00+01:00", "2027-01-02T10:00:00+01:00"),
            Event("cancelled", "2027-01-01T12:00:00+01:00", "2027-01-01T13:00:00+01:00", status: "cancelled"),
            AllDay("all-day-today", "2027-01-01", "2027-01-02"),
            Event("next-week", "2027-01-08T09:00:00+01:00", "2027-01-08T10:00:00+01:00")
        };

        var selected = CalendarEventSelector.SelectUpcoming(events, now.ToUniversalTime(), Warsaw, 3);

        Assert.Equal(["all-day-today", "now-running", "later-today"], selected.Select(e => e.Title).ToArray());
        Assert.True(selected[0].AllDay);
    }

    [Fact]
    public void SelectUpcoming_RespectsMaxEvents()
    {
        var now = new DateTimeOffset(2027, 1, 1, 7, 0, 0, TimeSpan.FromHours(1));
        var events = Enumerable.Range(1, 8)
            .Select(i => Event($"e{i}", $"2027-01-0{Math.Min(i, 9)}T12:00:00+01:00", $"2027-01-0{Math.Min(i, 9)}T13:00:00+01:00"))
            .ToArray();

        var selected = CalendarEventSelector.SelectUpcoming(events, now.ToUniversalTime(), Warsaw, 6);
        Assert.Equal(6, selected.Count);
        Assert.Equal("e1", selected[0].Title);
        Assert.Equal("e6", selected[^1].Title);
    }

    [Fact]
    public void GroupByDate_GroupsUpcomingEventsUnderCalendarDates()
    {
        var events = new[]
        {
            new CalendarEventItem
            {
                Title = "rano",
                AllDay = false,
                Start = new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.FromHours(1)),
                End = new DateTimeOffset(2027, 1, 1, 11, 0, 0, TimeSpan.FromHours(1))
            },
            new CalendarEventItem
            {
                Title = "wieczór",
                AllDay = false,
                Start = new DateTimeOffset(2027, 1, 1, 18, 0, 0, TimeSpan.FromHours(1)),
                End = new DateTimeOffset(2027, 1, 1, 19, 0, 0, TimeSpan.FromHours(1))
            },
            new CalendarEventItem
            {
                Title = "jutro",
                AllDay = true,
                Start = new DateTimeOffset(2027, 1, 2, 0, 0, 0, TimeSpan.FromHours(1)),
                End = new DateTimeOffset(2027, 1, 3, 0, 0, 0, TimeSpan.FromHours(1))
            }
        };

        var groups = CalendarEventSelector.GroupByDate(events, Warsaw);

        Assert.Equal(2, groups.Count);
        Assert.Equal(new DateOnly(2027, 1, 1), groups[0].Date);
        Assert.Equal(["rano", "wieczór"], groups[0].Events.Select(e => e.Title).ToArray());
        Assert.Equal(new DateOnly(2027, 1, 2), groups[1].Date);
        Assert.Equal("2027.01.01", PolishDateFormatter.FormatCalendarHeader(groups[0].Date));
    }

    private static GoogleEvent Event(string title, string start, string end, string status = "confirmed")
        => new()
        {
            Summary = title,
            Status = status,
            Start = new GoogleEventDate { DateTime = start },
            End = new GoogleEventDate { DateTime = end }
        };

    private static GoogleEvent AllDay(string title, string start, string end)
        => new()
        {
            Summary = title,
            Status = "confirmed",
            Start = new GoogleEventDate { Date = start },
            End = new GoogleEventDate { Date = end }
        };
}
