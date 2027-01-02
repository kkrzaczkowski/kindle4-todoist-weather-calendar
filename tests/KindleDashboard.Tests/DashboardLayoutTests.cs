using KindleDashboard.Rendering;

namespace KindleDashboard.Tests;

public class DashboardLayoutTests
{
    private const int Available = 578;

    [Fact]
    public void Plan_UsesLargestTextWhenEverythingFits()
    {
        var layout = DashboardLayout.Plan(Available, [2, 1], [1, 1, 1]);

        Assert.Equal(Density.All[0], layout.Density);
        Assert.Equal(3, layout.VisibleEvents);
        Assert.Equal([1, 1, 1], layout.VisibleTasks);
        Assert.Equal(Available, layout.CalendarContentHeight + layout.TasksContentHeight);
    }

    [Fact]
    public void Plan_HidesItemsOnlyAtSmallestText()
    {
        var layout = DashboardLayout.Plan(Available, [2, 2, 2, 2, 2, 2, 2, 2, 2, 2], [6, 6, 6]);

        Assert.Equal(Density.All[^1], layout.Density);
        Assert.InRange(layout.VisibleEvents, 6, 19);
        Assert.True(layout.TasksContentHeight >= DashboardLayout.TasksMinContentHeight);
        Assert.True(layout.Density.GroupsHeight(layout.VisibleTasks) <= layout.TasksContentHeight);
        Assert.Equal(Available, layout.CalendarContentHeight + layout.TasksContentHeight);
    }

    [Fact]
    public void Plan_LongOverdueListDoesNotHideOtherGroups()
    {
        var layout = DashboardLayout.Plan(Available, [1, 1, 1, 1, 1, 1], [6, 6, 6]);

        Assert.All(layout.VisibleTasks, count => Assert.True(count >= 2));
    }

    [Fact]
    public void Plan_MessageSectionsLeaveTheRestToTasks()
    {
        var layout = DashboardLayout.Plan(Available, [], [6, 6, 6]);

        Assert.Equal(DashboardLayout.MessageHeight, layout.CalendarContentHeight);
        Assert.Equal([6, 6, 6], layout.VisibleTasks);
    }
}