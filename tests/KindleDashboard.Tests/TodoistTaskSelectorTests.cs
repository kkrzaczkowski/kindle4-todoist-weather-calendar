using KindleDashboard.Models;
using KindleDashboard.Services;

namespace KindleDashboard.Tests;

public class TodoistTaskSelectorTests
{
    private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");

    [Fact]
    public void GroupByDue_SplitsPastTodayAndFuture()
    {
        var now = new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.FromHours(1));
        var tasks = new[]
        {
            Task("today-open", "2027-01-01", checkedTask: false, priority: 1, projectId: "p1"),
            Task("overdue-open", "2026-12-30", checkedTask: false, priority: 4, projectId: "p1"),
            Task("tomorrow", "2027-01-02", checkedTask: false, priority: 4, projectId: "p2"),
            Task("today-done", "2027-01-01", checkedTask: true, priority: 4, projectId: "p1"),
            Task("no-due", dueDate: null, checkedTask: false, priority: 2, projectId: "p1"),
            new TodoistApiTask
            {
                Content = "deleted",
                Checked = false,
                IsDeleted = true,
                Priority = 4,
                ProjectId = "p1",
                Due = new TodoistDue { Date = "2027-01-01" }
            }
        };
        var projects = new Dictionary<string, string>
        {
            ["p1"] = "Projekt 1",
            ["p2"] = "Dom"
        };

        var grouped = TodoistTaskSelector.GroupByDue(tasks, now, Warsaw, projects);

        Assert.Equal(["overdue-open"], grouped.Past.Select(t => t.Content).ToArray());
        Assert.Equal(["today-open"], grouped.Today.Select(t => t.Content).ToArray());
        Assert.Equal(["tomorrow"], grouped.Future.Select(t => t.Content).ToArray());
        Assert.Equal("Projekt 1", grouped.Today[0].ProjectName);
        Assert.Equal("Dom", grouped.Future[0].ProjectName);
        Assert.True(grouped.Past[0].Overdue);
        Assert.False(grouped.Today[0].Overdue);
    }

    [Fact]
    public void GroupByDue_SortsByDateTimeThenPriority()
    {
        var now = new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.FromHours(1));
        var tasks = new[]
        {
            Task("today-low", "2027-01-01T11:00:00", checkedTask: false, priority: 1),
            Task("today-high", "2027-01-01T11:00:00", checkedTask: false, priority: 4),
            Task("today-early", "2027-01-01T08:30:00", checkedTask: false, priority: 1),
            Task("overdue-later-day", "2026-12-31", checkedTask: false, priority: 1),
            Task("overdue-earlier-day", "2026-12-29", checkedTask: false, priority: 2),
            Task("future-later", "2027-01-04", checkedTask: false, priority: 1),
            Task("future-sooner", "2027-01-03T09:00:00", checkedTask: false, priority: 2)
        };

        var grouped = TodoistTaskSelector.GroupByDue(tasks, now, Warsaw);

        Assert.Equal(["overdue-earlier-day", "overdue-later-day"], grouped.Past.Select(t => t.Content).ToArray());
        Assert.Equal(["today-early", "today-high", "today-low"], grouped.Today.Select(t => t.Content).ToArray());
        Assert.Equal(["future-sooner", "future-later"], grouped.Future.Select(t => t.Content).ToArray());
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

        var (visible, remaining) = TodoistTaskSelector.Cap(tasks, 6);
        Assert.Equal(6, visible.Count);
        Assert.Equal(4, remaining);
    }

    private static TodoistApiTask Task(string content, string? dueDate, bool checkedTask, int priority, string? projectId = null)
        => new()
        {
            Content = content,
            Checked = checkedTask,
            IsDeleted = false,
            Priority = priority,
            ProjectId = projectId,
            Due = dueDate is null ? null : new TodoistDue { Date = dueDate }
        };
}
