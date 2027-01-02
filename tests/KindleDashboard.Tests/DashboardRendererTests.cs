using KindleDashboard.Models;
using KindleDashboard.Rendering;
using KindleDashboard.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace KindleDashboard.Tests;

public class DashboardRendererTests
{
    [Fact]
    public void Render_Produces600x800GrayscalePngWithoutAlpha()
    {
        var renderer = new DashboardRenderer();
        var png = renderer.Render(CreateFilledSnapshot(), TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
        var info = PngInspector.Read(png);

        Assert.Equal(600, info.Width);
        Assert.Equal(800, info.Height);
        Assert.Equal(8, info.BitDepth);
        Assert.Equal(0, info.ColorType);
        Assert.False(info.HasTransparencyChunk);
        Assert.True(png.Length > 1000);
        Assert.Equal(600, DashboardRenderer.Width);
        Assert.Equal(800, DashboardRenderer.Height);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(45)]
    [InlineData(53)]
    [InlineData(61)]
    [InlineData(71)]
    [InlineData(95)]
    [InlineData(1234)]
    public void Render_WeatherIconsKeepKindlePngConstraints(int weatherCode)
    {
        var renderer = new DashboardRenderer();
        var snapshot = CreateFilledSnapshot();
        snapshot = new DashboardSnapshot
        {
            LocalNow = snapshot.LocalNow,
            BatteryPercent = snapshot.BatteryPercent,
            Weather = new WeatherSection
            {
                Success = true,
                LocationName = "Racibórz",
                Sunrise = snapshot.Weather.Sunrise,
                Sunset = snapshot.Weather.Sunset,
                Today = new WeatherDay
                {
                    WeatherCode = weatherCode,
                    Condition = WeatherCodes.ToPolishLabel(weatherCode),
                    HighC = 3,
                    LowC = -1,
                    PrecipitationProbability = 2
                },
                Tomorrow = snapshot.Weather.Tomorrow
            },
            Calendar = snapshot.Calendar,
            Tasks = snapshot.Tasks
        };

        var png = renderer.Render(snapshot, TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
        var info = PngInspector.Read(png);
        Assert.Equal(600, info.Width);
        Assert.Equal(800, info.Height);
        Assert.Equal(8, info.BitDepth);
        Assert.Equal(0, info.ColorType);
        Assert.False(info.HasTransparencyChunk);
    }

    [Fact]
    public void Render_StacksCalendarAboveTasksWithoutColumnDivider()
    {
        var renderer = new DashboardRenderer();
        var png = renderer.Render(CreateFilledSnapshot(), TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
        using var image = Image.Load<L8>(png);

        var verticalDark = 0;
        for (var y = 250; y < 780; y++)
        {
            if (image[300, y].PackedValue < 40)
            {
                verticalDark++;
            }
        }

        Assert.True(verticalDark < 8, $"unexpected column divider pixels: {verticalDark}");

        var splitRows = 0;
        for (var y = 300; y < 560; y++)
        {
            var dark = 0;
            for (var x = 20; x < 580; x++)
            {
                if (image[x, y].PackedValue < 40)
                {
                    dark++;
                }
            }

            if (dark > 500)
            {
                splitRows++;
            }
        }

        Assert.True(splitRows >= 2, "expected a horizontal divider between calendar and tasks");
    }

    [Fact]
    public void Render_ErrorSectionsStillProducePng()
    {
        var renderer = new DashboardRenderer();
        var snapshot = new DashboardSnapshot
        {
            LocalNow = new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.FromHours(1)),
            BatteryPercent = null,
            Weather = WeatherSection.Failed("Racibórz", "Nie udało się pobrać pogody"),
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

    internal static DashboardSnapshot CreateFilledSnapshot()
        => new()
        {
            LocalNow = new DateTimeOffset(2027, 1, 1, 19, 0, 0, TimeSpan.FromHours(1)),
            BatteryPercent = 85,
            Weather = new WeatherSection
            {
                Success = true,
                LocationName = "Racibórz",
                Sunrise = "07:45",
                Sunset = "15:32",
                Today = new WeatherDay
                {
                    WeatherCode = 3,
                    Condition = "Pochmurno",
                    HighC = 3,
                    LowC = -1,
                    PrecipitationProbability = 2
                },
                Tomorrow = new WeatherDay
                {
                    WeatherCode = 61,
                    Condition = "Słaby deszcz",
                    HighC = 4,
                    LowC = 0,
                    PrecipitationProbability = 40
                }
            },
            Calendar = new CalendarSection
            {
                Success = true,
                Events =
                [
                    new CalendarEventItem
                    {
                        Title = "doctor appointment",
                        AllDay = false,
                        Start = new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.FromHours(1)),
                        End = new DateTimeOffset(2027, 1, 1, 11, 0, 0, TimeSpan.FromHours(1))
                    },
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
                Past =
                [
                    new TodoistTaskItem
                    {
                        Content = "Oddać książki do biblioteki",
                        DueDate = new DateOnly(2026, 12, 30),
                        Priority = 4,
                        Overdue = true,
                        ProjectName = "Dom"
                    }
                ],
                Today =
                [
                    new TodoistTaskItem
                    {
                        Content = "Przegląd projektu",
                        DueDate = new DateOnly(2027, 1, 1),
                        DueTime = new TimeOnly(18, 0),
                        Priority = 3,
                        ProjectName = "Projekt 1"
                    }
                ],
                Future =
                [
                    new TodoistTaskItem
                    {
                        Content = "Napisać raport kwartalny",
                        DueDate = new DateOnly(2027, 1, 3),
                        Priority = 4,
                        ProjectName = "Praca"
                    }
                ]
            }
        };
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
