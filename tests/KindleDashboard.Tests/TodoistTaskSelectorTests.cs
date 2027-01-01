using KindleDashboard.Models;
using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class TodoistTaskSelectorTests
{
    private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");

    [Fact]
    public void SelectTodayAndOverdue_FiltersIncompleteTodayAndOverdue()
    {
        var now = new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.FromHours(1));
        var tasks = new[]
        {
            Task("today-open", "2027-01-01", checkedTask: false, priority: 1),
            Task("overdue-open", "2026-12-30", checkedTask: false, priority: 4),
            Task("tomorrow", "2027-01-02", checkedTask: false, priority: 4),
            Task("today-done", "2027-01-01", checkedTask: true, priority: 4),
            Task("no-due", dueDate: null, checkedTask: false, priority: 2),
            new TodoistApiTask
            {
                Content = "deleted",
                Checked = false,
                IsDeleted = true,
                Priority = 4,
                Due = new TodoistDue { Date = "2027-01-01" }
            }
        };

        var selected = TodoistTaskSelector.SelectTodayAndOverdue(tasks, now, Warsaw);

        Assert.Equal(["overdue-open", "today-open"], selected.Select(t => t.Content).ToArray());
        Assert.True(selected[0].Overdue);
        Assert.False(selected[1].Overdue);
    }

    [Fact]
    public void SelectTodayAndOverdue_SortsOverdueThenTimeThenPriority()
    {
        var now = new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.FromHours(1));
        var tasks = new[]
        {
            Task("today-low", "2027-01-01T11:00:00", checkedTask: false, priority: 1),
            Task("today-high", "2027-01-01T11:00:00", checkedTask: false, priority: 4),
            Task("today-early", "2027-01-01T08:30:00", checkedTask: false, priority: 1),
            Task("overdue-later-day", "2026-12-31", checkedTask: false, priority: 1),
            Task("overdue-earlier-day", "2026-12-29", checkedTask: false, priority: 2)
        };

        var selected = TodoistTaskSelector.SelectTodayAndOverdue(tasks, now, Warsaw);

        Assert.Equal(
            ["overdue-earlier-day", "overdue-later-day", "today-early", "today-high", "today-low"],
            selected.Select(t => t.Content).ToArray());
    }

    [Fact]
    public void Cap_ReturnsRemainderCount()
    {
        var tasks = Enumerable.Range(1, 10)
            .Select(i => new TodoistTaskItem
            {
                Content = $"t{i}",
                DueDate = new DateOnly(2027, 1, 1),
                Priority = 1
            })
            .ToArray();

        var (visible, remaining) = TodoistTaskSelector.Cap(tasks, 8);
        Assert.Equal(8, visible.Count);
        Assert.Equal(2, remaining);
    }

    private static TodoistApiTask Task(string content, string? dueDate, bool checkedTask, int priority)
        => new()
        {
            Content = content,
            Checked = checkedTask,
            IsDeleted = false,
            Priority = priority,
            Due = dueDate is null ? null : new TodoistDue { Date = dueDate }
        };
}
