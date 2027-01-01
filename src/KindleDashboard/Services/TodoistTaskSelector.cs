using System.Globalization;
using KindleDashboard.Models;

namespace KindleDashboard.Services;

internal static class TodoistTaskSelector
{
    public static IReadOnlyList<TodoistTaskItem> SelectTodayAndOverdue(
        IEnumerable<TodoistApiTask> tasks,
        DateTimeOffset localNow,
        TimeZoneInfo timeZone)
    {
        var today = DateOnly.FromDateTime(localNow.DateTime);
        var selected = new List<TodoistTaskItem>();

        foreach (var task in tasks)
        {
            if (task.Checked || task.IsDeleted || string.IsNullOrWhiteSpace(task.Content) || task.Due is null)
            {
                continue;
            }

            if (!TryParseDue(task.Due, timeZone, out var dueDate, out var dueTime))
            {
                continue;
            }

            var overdue = dueDate < today || (dueDate == today && dueTime is TimeOnly time && time < TimeOnly.FromDateTime(localNow.DateTime));
            var dueToday = dueDate == today;
            if (!overdue && !dueToday)
            {
                continue;
            }

            selected.Add(new TodoistTaskItem
            {
                Content = task.Content.Trim(),
                DueDate = dueDate,
                DueTime = dueTime,
                Priority = task.Priority,
                Overdue = overdue
            });
        }

        return selected
            .OrderByDescending(t => t.Overdue)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.DueTime ?? TimeOnly.MaxValue)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.Content, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static (IReadOnlyList<TodoistTaskItem> Visible, int Remaining) Cap(IReadOnlyList<TodoistTaskItem> tasks, int limit)
    {
        if (limit < 1)
        {
            return ([], tasks.Count);
        }

        if (tasks.Count <= limit)
        {
            return (tasks, 0);
        }

        return (tasks.Take(limit).ToArray(), tasks.Count - limit);
    }

    internal static bool TryParseDue(TodoistDue due, TimeZoneInfo timeZone, out DateOnly dueDate, out TimeOnly? dueTime)
    {
        dueDate = default;
        dueTime = null;

        if (!string.IsNullOrWhiteSpace(due.Datetime) && TryParseDateTime(due.Datetime, timeZone, out var fromDatetime))
        {
            dueDate = DateOnly.FromDateTime(fromDatetime.DateTime);
            dueTime = TimeOnly.FromDateTime(fromDatetime.DateTime);
            return true;
        }

        if (string.IsNullOrWhiteSpace(due.Date))
        {
            return false;
        }

        var raw = due.Date.Trim();
        if (raw.Contains('T', StringComparison.Ordinal) && TryParseDateTime(raw, timeZone, out var fromDateField))
        {
            dueDate = DateOnly.FromDateTime(fromDateField.DateTime);
            dueTime = TimeOnly.FromDateTime(fromDateField.DateTime);
            return true;
        }

        if (DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out dueDate))
        {
            return true;
        }

        return false;
    }

    private static bool TryParseDateTime(string raw, TimeZoneInfo timeZone, out DateTimeOffset local)
    {
        local = default;
        if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
        {
            local = TimeZoneInfo.ConvertTime(parsed, timeZone);
            return true;
        }

        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var unspecified))
        {
            var assumed = DateTime.SpecifyKind(unspecified, DateTimeKind.Unspecified);
            local = new DateTimeOffset(assumed, timeZone.GetUtcOffset(assumed));
            return true;
        }

        return false;
    }
}
