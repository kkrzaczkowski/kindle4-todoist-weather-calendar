namespace KindleDashboard.Rendering;

internal sealed record Density(float BodySize, int RowHeight, int HeadingHeight, int GroupGap)
{
    public static readonly IReadOnlyList<Density> All =
    [
        new(18f, 28, 29, 14),
        new(16.5f, 24, 25, 11),
        new(15f, 20, 22, 8),
        new(14f, 18, 20, 6)
    ];

    public int GroupsHeight(IReadOnlyList<int> itemsPerGroup)
        => itemsPerGroup.Count == 0
            ? 0
            : (itemsPerGroup.Count * HeadingHeight)
                + (itemsPerGroup.Sum() * RowHeight)
                + ((itemsPerGroup.Count - 1) * GroupGap);
}

/// <summary>
/// Splits the space below the header between the calendar and task sections. It picks the largest
/// text size at which everything fits; when even the smallest does not fit, it hides items.
/// </summary>
internal sealed record DashboardLayout(
    Density Density,
    int CalendarContentHeight,
    int TasksContentHeight,
    int VisibleEvents,
    IReadOnlyList<int> VisibleTasks)
{
    public const int MessageHeight = 52;
    public const int TasksMinContentHeight = 292;

    /// <param name="eventsPerDate">Event count per date; empty when the section shows a message.</param>
    /// <param name="tasksPerGroup">Task count per group; empty when the section shows a message.</param>
    public static DashboardLayout Plan(
        int availableContentHeight,
        IReadOnlyList<int> eventsPerDate,
        IReadOnlyList<int> tasksPerGroup)
    {
        foreach (var density in Density.All)
        {
            var calendarHeight = ContentHeight(density, eventsPerDate);
            if (calendarHeight + ContentHeight(density, tasksPerGroup) <= availableContentHeight)
            {
                return new DashboardLayout(
                    density,
                    calendarHeight,
                    availableContentHeight - calendarHeight,
                    eventsPerDate.Sum(),
                    tasksPerGroup);
            }
        }

        var compact = Density.All[^1];
        var tasksReserve = Math.Min(ContentHeight(compact, tasksPerGroup), TasksMinContentHeight);
        var visibleEvents = FitEvents(compact, eventsPerDate, availableContentHeight - tasksReserve, out var calendarUsed);
        var tasksHeight = availableContentHeight - calendarUsed;
        return new DashboardLayout(
            compact,
            calendarUsed,
            tasksHeight,
            visibleEvents,
            FitTasks(compact, tasksPerGroup, tasksHeight));
    }

    private static int ContentHeight(Density density, IReadOnlyList<int> itemsPerGroup)
        => itemsPerGroup.Count == 0 ? MessageHeight : density.GroupsHeight(itemsPerGroup);

    private static int FitEvents(Density density, IReadOnlyList<int> eventsPerDate, int maxHeight, out int usedHeight)
    {
        if (eventsPerDate.Count == 0)
        {
            usedHeight = MessageHeight;
            return 0;
        }

        var visible = 0;
        usedHeight = 0;
        foreach (var count in eventsPerDate)
        {
            var start = usedHeight + (usedHeight == 0 ? 0 : density.GroupGap) + density.HeadingHeight;
            var fitting = Math.Min(count, (maxHeight - start) / density.RowHeight);
            if (fitting <= 0)
            {
                break;
            }

            visible += fitting;
            usedHeight = start + (fitting * density.RowHeight);
            if (fitting < count)
            {
                break;
            }
        }

        return visible;
    }

    // Rows are dealt out one group at a time so a long overdue list cannot hide today's tasks.
    private static int[] FitTasks(Density density, IReadOnlyList<int> tasksPerGroup, int height)
    {
        var visible = new int[tasksPerGroup.Count];
        var rows = (height - density.GroupsHeight(visible)) / density.RowHeight;
        var added = true;
        while (rows > 0 && added)
        {
            added = false;
            for (var i = 0; i < visible.Length && rows > 0; i++)
            {
                if (visible[i] < tasksPerGroup[i])
                {
                    visible[i]++;
                    rows--;
                    added = true;
                }
            }
        }

        return visible;
    }
}
