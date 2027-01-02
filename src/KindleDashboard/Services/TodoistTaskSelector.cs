using System.Globalization;
using KindleDashboard.Models;

namespace KindleDashboard.Services;

internal static class TodoistTaskSelector
{
    public static TodoistGroups GroupByDue(
        IEnumerable<TodoistApiTask> tasks,
        DateTimeOffset localNow,
        TimeZoneInfo timeZone,
        IReadOnlyDictionary<string, string>? projectNames = null)
    {
        var today = DateOnly.FromDateTime(localNow.DateTime);
        var past = new List<TodoistTaskItem>();
        var dueToday = new List<TodoistTaskItem>();
        var future = new List<TodoistTaskItem>();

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

            string? projectName = null;
            if (!string.IsNullOrWhiteSpace(task.ProjectId)
                && projectNames is not null
                && projectNames.TryGetValue(task.ProjectId, out var mapped))
            {
                projectName = mapped;
            }

            var item = new TodoistTaskItem
            {
                Content = task.Content.Trim(),
                DueDate = dueDate,
                DueTime = dueTime,
                Priority = task.Priority,
                Overdue = dueDate < today,
                ProjectName = projectName
            };

            if (dueDate < today)
            {
                past.Add(item);
            }
            else if (dueDate == today)
            {
                dueToday.Add(item);
            }
            else
            {
                future.Add(item);
            }
        }

        return new TodoistGroups(Sort(past), Sort(dueToday), Sort(future));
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

    private static IReadOnlyList<TodoistTaskItem> Sort(List<TodoistTaskItem> tasks)
        => tasks
            .OrderBy(t => t.DueDate)
            .ThenBy(t => t.DueTime ?? TimeOnly.MaxValue)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.Content, StringComparer.OrdinalIgnoreCase)
            .ToArray();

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

internal sealed record TodoistGroups(
    IReadOnlyList<TodoistTaskItem> Past,
    IReadOnlyList<TodoistTaskItem> Today,
    IReadOnlyList<TodoistTaskItem> Future);
