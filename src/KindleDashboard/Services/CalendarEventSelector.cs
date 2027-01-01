using System.Globalization;
using KindleDashboard.Models;

namespace KindleDashboard.Services;

internal static class CalendarEventSelector
{
    public static IReadOnlyList<CalendarEventItem> SelectUpcoming(
        IEnumerable<GoogleEvent> events,
        DateTimeOffset utcNow,
        TimeZoneInfo timeZone,
        int maxEvents)
    {
        var mapped = new List<CalendarEventItem>();

        foreach (var item in events)
        {
            if (string.Equals(item.Status, "cancelled", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TryMap(item, timeZone, out var mappedEvent))
            {
                continue;
            }

            if (mappedEvent.End <= utcNow)
            {
                continue;
            }

            mapped.Add(mappedEvent);
        }

        return mapped
            .OrderBy(e => e.Start)
            .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Max(1, maxEvents))
            .ToArray();
    }

    public static IReadOnlyList<CalendarDateGroup> GroupByDate(
        IEnumerable<CalendarEventItem> events,
        TimeZoneInfo timeZone)
    {
        return events
            .GroupBy(item => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.Start, timeZone).DateTime))
            .OrderBy(group => group.Key)
            .Select(group => new CalendarDateGroup
            {
                Date = group.Key,
                Events = group.ToArray()
            })
            .ToArray();
    }

    internal static bool TryMap(GoogleEvent item, TimeZoneInfo timeZone, out CalendarEventItem mapped)
    {
        mapped = null!;
        if (item.Start is null || item.End is null)
        {
            return false;
        }

        var title = string.IsNullOrWhiteSpace(item.Summary) ? "(bez tytułu)" : item.Summary.Trim();

        if (!string.IsNullOrWhiteSpace(item.Start.Date) && string.IsNullOrWhiteSpace(item.Start.DateTime))
        {
            if (!DateOnly.TryParse(item.Start.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var startDate))
            {
                return false;
            }

            var endDate = startDate.AddDays(1);
            if (!string.IsNullOrWhiteSpace(item.End.Date)
                && DateOnly.TryParse(item.End.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedEnd))
            {
                endDate = parsedEnd;
            }

            var startLocal = startDate.ToDateTime(TimeOnly.MinValue);
            var endLocal = endDate.ToDateTime(TimeOnly.MinValue);
            mapped = new CalendarEventItem
            {
                Title = title,
                AllDay = true,
                Start = new DateTimeOffset(startLocal, timeZone.GetUtcOffset(startLocal)),
                End = new DateTimeOffset(endLocal, timeZone.GetUtcOffset(endLocal))
            };
            return true;
        }

        if (!TryParseEventDateTime(item.Start, timeZone, out var start)
            || !TryParseEventDateTime(item.End, timeZone, out var end))
        {
            return false;
        }

        mapped = new CalendarEventItem
        {
            Title = title,
            AllDay = false,
            Start = start,
            End = end
        };
        return true;
    }

    private static bool TryParseEventDateTime(GoogleEventDate value, TimeZoneInfo fallbackZone, out DateTimeOffset result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(value.DateTime))
        {
            return false;
        }

        if (DateTimeOffset.TryParse(value.DateTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out result))
        {
            return true;
        }

        if (!DateTime.TryParse(value.DateTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return false;
        }

        var zone = fallbackZone;
        if (!string.IsNullOrWhiteSpace(value.TimeZone))
        {
            try
            {
                zone = TimeZoneInfo.FindSystemTimeZoneById(value.TimeZone);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        result = new DateTimeOffset(unspecified, zone.GetUtcOffset(unspecified));
        return true;
    }
}
