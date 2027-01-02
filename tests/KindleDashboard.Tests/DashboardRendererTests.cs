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
        var snapshot = CreateFilledSnapshot(weatherCode);

        var png = renderer.Render(snapshot, TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
        var info = PngInspector.Read(png);
        Assert.Equal(600, info.Width);
        Assert.Equal(800, info.Height);
        Assert.Equal(8, info.BitDepth);
        Assert.Equal(0, info.ColorType);
        Assert.False(info.HasTransparencyChunk);
    }

    [Theory]
    [InlineData("filled")]
    [InlineData("crowded")]
    [InlineData("failed")]
    [InlineData("empty")]
    public void Render_StacksFullWidthSectionsWithoutBorders(string scenario)
    {
        using var image = Render(CreateSnapshot(scenario));

        var bars = FindTitleBars(image);

        Assert.Equal(3, bars.Count);
        Assert.Equal(0, bars[0]);
        Assert.InRange(DashboardRenderer.HeaderHeight, 130, 150);
        Assert.Equal(DashboardRenderer.HeaderHeight, bars[1]);

        // Text may bleed a pixel or two past the inset through antialiasing.
        const int clearEdge = DashboardRenderer.Inset - 2;
        const int clearBottom = 4;
        int[] sectionEnds = [bars[1], bars[2], DashboardRenderer.Height];
        for (var y = 0; y < DashboardRenderer.Height; y++)
        {
            var inBar = bars.Any(bar => y >= bar && y < bar + DashboardRenderer.TitleBarHeight);
            var atSectionEnd = sectionEnds.Any(end => y >= end - clearBottom && y < end);
            for (var x = 0; x < DashboardRenderer.Width; x++)
            {
                if (atSectionEnd || x < clearEdge || x >= DashboardRenderer.Width - clearEdge)
                {
                    Assert.True(image[x, y].PackedValue == (inBar ? 0 : 255), $"unexpected pixel at {x},{y}");
                }
            }
        }
    }

    [Fact]
    public void Render_SeparatesHeaderColumnsOnlyInTitleBar()
    {
        using var image = Render(CreateFilledSnapshot());

        foreach (var x in new[] { DashboardRenderer.HeaderColumnWidth, DashboardRenderer.HeaderColumnWidth * 2 })
        {
            Assert.Equal(255, image[x, DashboardRenderer.TitleBarHeight / 2].PackedValue);
            for (var y = DashboardRenderer.TitleBarHeight; y < DashboardRenderer.HeaderHeight; y++)
            {
                Assert.True(image[x, y].PackedValue == 255, $"column line in the header body at {x},{y}");
            }
        }
    }
    [Fact]
    public void Render_KeepsRoomForTasksWhenCalendarIsFull()
    {
        using var image = Render(CreateSnapshot("crowded"));

        var tasksTop = FindTitleBars(image)[2];

        Assert.True(DashboardRenderer.Height - tasksTop >= 268, $"tasks section starts too low: {tasksTop}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(86)]
    public void Render_CentersConditionUnderColumnTitle(int weatherCode)
    {
        using var image = Render(CreateFilledSnapshot(weatherCode));
        const int columnWidth = DashboardRenderer.HeaderColumnWidth;
        const int conditionTop = DashboardRenderer.TitleBarHeight + 64;

        var inkColumns = Enumerable.Range(0, columnWidth)
            .Where(x => Enumerable.Range(conditionTop, DashboardRenderer.HeaderHeight - conditionTop).Any(y => image[x, y].PackedValue < 128))
            .ToArray();

        var inkCenter = (inkColumns[0] + inkColumns[^1]) / 2f;
        Assert.InRange(inkCenter, (columnWidth / 2f) - 2, (columnWidth / 2f) + 2);
    }

    [Fact]
    public void Render_ShowsMarkdownLinkTextInsteadOfUrl()
    {
        var plain = RenderTask("Weź udział w quizie", "Dom");
        var markdown = RenderTask("Weź udział w [quizie](https://todoist.com/quiz)", "Dom \U0001F3E1");

        Assert.Equal(plain, markdown);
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

    private static byte[] RenderTask(string content, string project)
    {
        var filled = CreateFilledSnapshot();
        return new DashboardRenderer().Render(
            new DashboardSnapshot
            {
                LocalNow = filled.LocalNow,
                BatteryPercent = filled.BatteryPercent,
                Weather = filled.Weather,
                Calendar = filled.Calendar,
                Tasks = new TodoistSection
                {
                    Success = true,
                    Today = [new TodoistTaskItem { Content = content, DueDate = new DateOnly(2027, 1, 1), ProjectName = project }]
                }
            },
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
    }

    private static Image<L8> Render(DashboardSnapshot snapshot)
        => Image.Load<L8>(new DashboardRenderer().Render(snapshot, TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw")));

    private static List<int> FindTitleBars(Image<L8> image)
    {
        // A title bar starts with solid black rows at the top of the image or directly below white.
        var bars = new List<int>();
        for (var y = 0; y < image.Height - 4; y++)
        {
            if (Enumerable.Range(y, 4).All(row => IsSolidRow(image, row)) && (y == 0 || image[image.Width / 2, y - 1].PackedValue == 255))
            {
                bars.Add(y);
            }
        }

        return bars;
    }

    private static bool IsSolidRow(Image<L8> image, int y)
    {
        for (var x = 0; x < image.Width; x++)
        {
            if (image[x, y].PackedValue != 0)
            {
                return false;
            }
        }

        return true;
    }

    internal static DashboardSnapshot CreateSnapshot(string scenario) => scenario switch
    {
        "filled" => CreateFilledSnapshot(),
        "crowded" => CreateCrowdedSnapshot(),
        "failed" => new DashboardSnapshot
        {
            LocalNow = new DateTimeOffset(2026, 10, 26, 8, 0, 0, TimeSpan.FromHours(1)),
            Weather = WeatherSection.Failed("Racibórz", "Nie udało się pobrać pogody"),
            Calendar = CalendarSection.Failed("Brak konfiguracji Google Calendar"),
            Tasks = TodoistSection.Failed("Brak tokenu Todoist")
        },
        "empty" => new DashboardSnapshot
        {
            LocalNow = new DateTimeOffset(2026, 10, 26, 8, 0, 0, TimeSpan.FromHours(1)),
            Weather = new WeatherSection { Success = true },
            Calendar = new CalendarSection { Success = true },
            Tasks = new TodoistSection { Success = true }
        },
        _ => throw new ArgumentOutOfRangeException(nameof(scenario))
    };

    private static DashboardSnapshot CreateCrowdedSnapshot()
    {
        var firstDay = new DateTimeOffset(2026, 10, 28, 7, 30, 0, TimeSpan.FromHours(1));
        string[] titles =
        [
            "Przegląd kwartalny z zespołem produktowym, omówienie wyników i planów na kolejny rok",
            "Dentysta",
            "Wywiadówka w szkole podstawowej nr 15",
            "Urodziny babci \U0001F382",
            "Serwis samochodu",
            "Spotkanie wspólnoty mieszkaniowej"
        ];
        var events = Enumerable.Range(0, 20).Select(i =>
        {
            var start = firstDay.AddDays(i / 2).AddHours(i % 2 * 5);
            return new CalendarEventItem
            {
                Title = titles[i % titles.Length],
                AllDay = i % 6 == 3,
                Start = start,
                End = start.AddHours(1)
            };
        }).ToArray();

        static TodoistTaskItem[] Tasks(string prefix, string project) => Enumerable.Range(1, 6).Select(i => new TodoistTaskItem
        {
            Content = i % 2 == 0
                ? $"{prefix} {i}"
                : $"{prefix} {i} z bardzo długim opisem, który na pewno nie zmieści się w jednym wierszu karty",
            DueDate = new DateOnly(2026, 10, 28),
            ProjectName = project
        }).ToArray();

        return new DashboardSnapshot
        {
            LocalNow = firstDay,
            BatteryPercent = 100,
            Weather = new WeatherSection
            {
                Success = true,
                Sunrise = "06:32",
                Sunset = "16:34",
                Today = new WeatherDay
                {
                    WeatherCode = 86,
                    Condition = WeatherCodes.ToPolishLabel(86),
                    HighC = -12,
                    LowC = -18,
                    PrecipitationProbability = 100
                },
                Tomorrow = new WeatherDay
                {
                    WeatherCode = 81,
                    Condition = WeatherCodes.ToPolishLabel(81),
                    HighC = 14,
                    LowC = -2
                }
            },
            Calendar = new CalendarSection { Success = true, Events = events },
            Tasks = new TodoistSection
            {
                Success = true,
                Past = Tasks("Zaległe zadanie", "Dom"),
                PastRemaining = 9,
                Today = Tasks("Dzisiejsze zadanie", "Getting Things Done w Todoist"),
                TodayRemaining = 2,
                Future = Tasks("Przyszłe zadanie", "Praca")
            }
        };
    }

    internal static DashboardSnapshot CreateFilledSnapshot(int todayWeatherCode = 3)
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
                    WeatherCode = todayWeatherCode,
                    Condition = WeatherCodes.ToPolishLabel(todayWeatherCode),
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
