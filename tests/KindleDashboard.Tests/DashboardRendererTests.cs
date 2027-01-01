using KindleDashboard.Models;
using KindleDashboard.Rendering;

namespace KindleDashboard.Tests;

public class DashboardRendererTests
{
    [Fact]
    public void Render_Produces600x800GrayscalePngWithoutAlpha()
    {
        var renderer = new DashboardRenderer();
        var snapshot = new DashboardSnapshot
        {
            LocalNow = new DateTimeOffset(2027, 1, 1, 19, 0, 0, TimeSpan.FromHours(1)),
            BatteryPercent = 85,
            Weather = new WeatherSection
            {
                Success = true,
                LocationName = "Warszawa",
                CurrentTemperatureC = 1.4,
                CurrentCondition = "Pochmurno",
                TodayHighC = 3,
                TodayLowC = -1,
                TomorrowCondition = "Słaby deszcz",
                TomorrowHighC = 4,
                TomorrowLowC = 0
            },
            Calendar = new CalendarSection
            {
                Success = true,
                Events =
                [
                    new CalendarEventItem
                    {
                        Title = "Spotkanie zespołu",
                        AllDay = false,
                        Start = new DateTimeOffset(2027, 1, 1, 20, 0, 0, TimeSpan.FromHours(1)),
                        End = new DateTimeOffset(2027, 1, 1, 21, 0, 0, TimeSpan.FromHours(1))
                    },
                    new CalendarEventItem
                    {
                        Title = "Kolacja u Ani",
                        AllDay = false,
                        Start = new DateTimeOffset(2027, 1, 2, 18, 30, 0, TimeSpan.FromHours(1)),
                        End = new DateTimeOffset(2027, 1, 2, 20, 0, 0, TimeSpan.FromHours(1))
                    },
                    new CalendarEventItem
                    {
                        Title = "Urlop",
                        AllDay = true,
                        Start = new DateTimeOffset(2027, 1, 4, 0, 0, 0, TimeSpan.FromHours(1)),
                        End = new DateTimeOffset(2027, 1, 6, 0, 0, 0, TimeSpan.FromHours(1))
                    }
                ]
            },
            Tasks = new TodoistSection
            {
                Success = true,
                VisibleTasks =
                [
                    new TodoistTaskItem
                    {
                        Content = "Oddać książki do biblioteki",
                        DueDate = new DateOnly(2026, 12, 30),
                        Priority = 4,
                        Overdue = true
                    },
                    new TodoistTaskItem
                    {
                        Content = "Kupić chleb i żurek",
                        DueDate = new DateOnly(2027, 1, 1),
                        DueTime = new TimeOnly(18, 0),
                        Priority = 3,
                        Overdue = true
                    },
                    new TodoistTaskItem
                    {
                        Content = "Napisać raport kwartalny",
                        DueDate = new DateOnly(2027, 1, 1),
                        DueTime = new TimeOnly(21, 0),
                        Priority = 4,
                        Overdue = false
                    }
                ],
                RemainingCount = 2
            }
        };

        var png = renderer.Render(snapshot, TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
        var info = PngInspector.Read(png);

        Assert.Equal(600, info.Width);
        Assert.Equal(800, info.Height);
        Assert.Equal(8, info.BitDepth);
        Assert.Equal(0, info.ColorType);
        Assert.False(info.HasTransparencyChunk);
        Assert.True(png.Length > 1000);
    }

    [Fact]
    public void Render_ErrorSectionsStillProducePng()
    {
        var renderer = new DashboardRenderer();
        var snapshot = new DashboardSnapshot
        {
            LocalNow = new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.FromHours(1)),
            BatteryPercent = null,
            Weather = WeatherSection.Failed("Warszawa", "Nie udało się pobrać pogody"),
            Calendar = CalendarSection.Failed("Brak konfiguracji Google Calendar"),
            Tasks = TodoistSection.Failed("Brak tokenu Todoist")
        };

        var png = renderer.Render(snapshot, TimeZoneInfo.Utc);
        var info = PngInspector.Read(png);
        Assert.Equal(600, info.Width);
        Assert.Equal(800, info.Height);
        Assert.Equal(0, info.ColorType);
        Assert.False(info.HasTransparencyChunk);
    }
}

internal static class PngInspector
{
    public static PngInfo Read(byte[] png)
    {
        Assert.True(png.Length > 33);
        Assert.Equal(137, png[0]);
        Assert.Equal((byte)'P', png[1]);
        Assert.Equal((byte)'N', png[2]);
        Assert.Equal((byte)'G', png[3]);

        var width = ReadInt32(png, 16);
        var height = ReadInt32(png, 20);
        var bitDepth = png[24];
        var colorType = png[25];
        var hasTrns = ContainsChunk(png, "tRNS");
        return new PngInfo(width, height, bitDepth, colorType, hasTrns);
    }

    private static bool ContainsChunk(byte[] png, string type)
    {
        var offset = 8;
        while (offset + 8 <= png.Length)
        {
            var length = ReadInt32(png, offset);
            var chunkType = System.Text.Encoding.ASCII.GetString(png, offset + 4, 4);
            if (chunkType == type)
            {
                return true;
            }

            if (chunkType == "IEND")
            {
                return false;
            }

            offset += 12 + length;
        }

        return false;
    }

    private static int ReadInt32(byte[] data, int offset)
        => (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
}

internal readonly record struct PngInfo(int Width, int Height, int BitDepth, int ColorType, bool HasTransparencyChunk);
