using System.Globalization;
using System.Reflection;
using KindleDashboard.Models;
using KindleDashboard.Services;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace KindleDashboard.Rendering;

internal sealed class DashboardRenderer
{
    public const int Width = 600;
    public const int Height = 800;
    private const int Margin = 16;
    private const int HeaderBottom = 228;
    private const int ColumnSplit = 300;

    private readonly Font _titleFont;
    private readonly Font _sectionFont;
    private readonly Font _bodyFont;
    private readonly Font _smallFont;
    private readonly Font _tinyFont;
    private readonly Font _weekdayFont;

    public DashboardRenderer()
    {
        var collection = new FontCollection();
        var regular = LoadFamily(collection, "KindleDashboard.Fonts.NotoSans-Regular.ttf");
        var bold = LoadFamily(collection, "KindleDashboard.Fonts.NotoSans-Bold.ttf");
        _titleFont = bold.CreateFont(20);
        _sectionFont = bold.CreateFont(18);
        _bodyFont = regular.CreateFont(15);
        _smallFont = regular.CreateFont(13);
        _tinyFont = regular.CreateFont(12);
        _weekdayFont = bold.CreateFont(22);
    }

    public byte[] Render(DashboardSnapshot snapshot, TimeZoneInfo timeZone)
    {
        using var image = new Image<L8>(Width, Height, new L8(255));
        image.Mutate(ctx => Draw(ctx, snapshot, timeZone));

        using var stream = new MemoryStream();
        image.Save(stream, new PngEncoder
        {
            ColorType = PngColorType.Grayscale,
            BitDepth = PngBitDepth.Bit8,
            TransparentColorMode = PngTransparentColorMode.Clear
        });
        return stream.ToArray();
    }

    private void Draw(IImageProcessingContext ctx, DashboardSnapshot snapshot, TimeZoneInfo timeZone)
    {
        DrawBattery(ctx, snapshot.BatteryPercent);
        DrawHeader(ctx, snapshot);
        ctx.Fill(Color.Black, new RectangleF(Margin, HeaderBottom, Width - (Margin * 2), 2));
        ctx.Fill(Color.Black, new RectangleF(ColumnSplit, HeaderBottom + 12, 2, Height - HeaderBottom - 28));
        DrawCalendar(ctx, snapshot.Calendar, timeZone);
        DrawTasks(ctx, snapshot.Tasks);
    }

    private void DrawHeader(IImageProcessingContext ctx, DashboardSnapshot snapshot)
    {
        var colWidth = (Width - (Margin * 2)) / 3f;
        DrawWeatherColumn(ctx, "Dziś", snapshot.Weather, snapshot.Weather.Today, Margin, colWidth);
        DrawWeatherColumn(ctx, "Jutro", snapshot.Weather, snapshot.Weather.Tomorrow, Margin + colWidth, colWidth);
        DrawDateColumn(ctx, snapshot, Margin + (colWidth * 2), colWidth);
    }

    private void DrawWeatherColumn(
        IImageProcessingContext ctx,
        string title,
        WeatherSection weather,
        WeatherDay day,
        float x,
        float width)
    {
        DrawText(ctx, title, _sectionFont, x, 18);
        if (!weather.Success)
        {
            DrawWrapped(ctx, weather.Error ?? "Nie udało się pobrać pogody", _smallFont, x, 52, width - 8, 3);
            return;
        }

        WeatherIcons.Draw(ctx, WeatherCodes.ToIcon(day.WeatherCode), x + 4, 48, 36);
        DrawText(ctx, Truncate(day.Condition, _smallFont, width - 52), _smallFont, x + 48, 56);
        DrawText(ctx, FormatHighLow(day.HighC, day.LowC), _titleFont, x, 96);
        var precip = day.PrecipitationProbability is int value ? $"{value}%" : "—";
        DrawText(ctx, precip, _bodyFont, x, 126);
        DrawText(ctx, weather.LocationName, _tinyFont, x, 152);
    }

    private void DrawDateColumn(IImageProcessingContext ctx, DashboardSnapshot snapshot, float x, float width)
    {
        DrawText(ctx, PolishDateFormatter.FormatWeekday(snapshot.LocalNow), _weekdayFont, x, 18);
        DrawText(ctx, Truncate(PolishDateFormatter.FormatDayMonthYear(snapshot.LocalNow), _bodyFont, width - 8), _bodyFont, x, 50);

        var sunrise = snapshot.Weather.Success ? snapshot.Weather.Sunrise ?? "—" : "—";
        var sunset = snapshot.Weather.Success ? snapshot.Weather.Sunset ?? "—" : "—";
        DrawText(ctx, $"Wschód {sunrise}", _smallFont, x, 96);
        DrawText(ctx, $"Zachód {sunset}", _smallFont, x, 118);
    }

    private void DrawBattery(IImageProcessingContext ctx, int? percent)
    {
        var label = BatteryParser.Format(percent);
        var labelWidth = MeasureWidth(label, _tinyFont);
        var iconWidth = 22f;
        var x = Width - Margin - labelWidth - iconWidth - 6;
        var y = 8f;

        ctx.Draw(Color.Black, 1.5f, new RectangularPolygon(x, y, iconWidth - 4, 12));
        ctx.Fill(Color.Black, new RectangleF(x + iconWidth - 4, y + 3, 3, 6));
        if (percent is int value)
        {
            var fill = Math.Clamp(value, 0, 100) / 100f * (iconWidth - 8);
            if (fill > 0)
            {
                ctx.Fill(Color.Black, new RectangleF(x + 2, y + 2, fill, 8));
            }
        }

        DrawText(ctx, label, _tinyFont, x + iconWidth + 2, y - 2);
    }

    private void DrawCalendar(IImageProcessingContext ctx, CalendarSection calendar, TimeZoneInfo timeZone)
    {
        var x = Margin;
        var width = ColumnSplit - Margin - 12;
        var y = HeaderBottom + 16;
        var maxY = Height - Margin;
        DrawText(ctx, "Kalendarz", _sectionFont, x, y);
        y += 28;

        if (!calendar.Success)
        {
            DrawWrapped(ctx, calendar.Error ?? "Nie udało się pobrać kalendarza", _smallFont, x, y, width, 3);
            return;
        }

        if (calendar.Events.Count == 0)
        {
            DrawText(ctx, "Brak nadchodzących wydarzeń", _smallFont, x, y);
            return;
        }

        foreach (var group in CalendarEventSelector.GroupByDate(calendar.Events, timeZone))
        {
            if (y + 36 > maxY)
            {
                break;
            }

            DrawText(ctx, PolishDateFormatter.FormatCalendarHeader(group.Date), _bodyFont, x, y);
            y += 20;

            foreach (var item in group.Events)
            {
                if (y + 18 > maxY)
                {
                    return;
                }

                var localStart = TimeZoneInfo.ConvertTime(item.Start, timeZone);
                var time = item.AllDay ? "cały dzień" : PolishDateFormatter.FormatTime(TimeOnly.FromDateTime(localStart.DateTime));
                var line = $"{time} - {item.Title}";
                DrawText(ctx, Truncate(line, _smallFont, width), _smallFont, x, y);
                y += 18;
            }

            y += 6;
        }
    }

    private void DrawTasks(IImageProcessingContext ctx, TodoistSection tasks)
    {
        var x = ColumnSplit + 12;
        var width = Width - Margin - x;
        var y = HeaderBottom + 16;
        var maxY = Height - Margin;
        DrawText(ctx, "Zadania", _sectionFont, x, y);
        y += 28;

        if (!tasks.Success)
        {
            DrawWrapped(ctx, tasks.Error ?? "Nie udało się pobrać zadań", _smallFont, x, y, width, 3);
            return;
        }

        if (tasks.Past.Count == 0 && tasks.Today.Count == 0 && tasks.Future.Count == 0)
        {
            DrawText(ctx, "Brak zadań", _smallFont, x, y);
            return;
        }

        y = DrawTaskGroup(ctx, "Zaległe", tasks.Past, tasks.PastRemaining, x, y, width, maxY);
        y = DrawTaskGroup(ctx, "Dziś", tasks.Today, tasks.TodayRemaining, x, y, width, maxY);
        DrawTaskGroup(ctx, "Przyszłe", tasks.Future, tasks.FutureRemaining, x, y, width, maxY);
    }

    private int DrawTaskGroup(
        IImageProcessingContext ctx,
        string title,
        IReadOnlyList<TodoistTaskItem> tasks,
        int remaining,
        float x,
        int y,
        float width,
        int maxY)
    {
        if (tasks.Count == 0 || y + 34 > maxY)
        {
            return y;
        }

        DrawText(ctx, title, _bodyFont, x, y);
        y += 20;

        foreach (var task in tasks)
        {
            if (y + 18 > maxY)
            {
                return y;
            }

            var line = string.IsNullOrWhiteSpace(task.ProjectName)
                ? $"- {task.Content}"
                : $"- {task.Content}  ({task.ProjectName})";
            DrawText(ctx, Truncate(line, _smallFont, width), _smallFont, x, y);
            y += 18;
        }

        if (remaining > 0 && y + 16 <= maxY)
        {
            DrawText(ctx, $"i jeszcze {remaining}", _tinyFont, x, y);
            y += 16;
        }

        return y + 8;
    }

    private void DrawWrapped(
        IImageProcessingContext ctx,
        string text,
        Font font,
        float x,
        int y,
        float width,
        int maxLines)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var line = "";
        var lines = 0;
        foreach (var word in words)
        {
            var candidate = string.IsNullOrEmpty(line) ? word : $"{line} {word}";
            if (MeasureWidth(candidate, font) <= width)
            {
                line = candidate;
                continue;
            }

            if (!string.IsNullOrEmpty(line))
            {
                DrawText(ctx, line, font, x, y);
                y += 16;
                lines++;
                if (lines >= maxLines)
                {
                    return;
                }
            }

            line = word;
        }

        if (!string.IsNullOrEmpty(line) && lines < maxLines)
        {
            DrawText(ctx, Truncate(line, font, width), font, x, y);
        }
    }

    private static void DrawText(IImageProcessingContext ctx, string text, Font font, float x, float y)
        => ctx.DrawText(text, font, Color.Black, new PointF(x, y));

    private static float MeasureWidth(string text, Font font)
        => TextMeasurer.MeasureSize(text, new TextOptions(font)).Width;

    private static string Truncate(string text, Font font, float maxWidth)
    {
        if (MeasureWidth(text, font) <= maxWidth)
        {
            return text;
        }

        const string ellipsis = "…";
        var trimmed = text;
        while (trimmed.Length > 1 && MeasureWidth(trimmed + ellipsis, font) > maxWidth)
        {
            trimmed = trimmed[..^1];
        }

        return trimmed + ellipsis;
    }

    private static string FormatHighLow(double? high, double? low)
        => $"{FormatTemp(high)} / {FormatTemp(low)}";

    private static string FormatTemp(double? value)
    {
        if (value is not double temp)
        {
            return "—";
        }

        var rounded = Math.Round(temp, MidpointRounding.AwayFromZero);
        return $"{rounded.ToString("0", CultureInfo.InvariantCulture)}°";
    }

    private static FontFamily LoadFamily(FontCollection collection, string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Brak osadzonej czcionki {resourceName}.");
        return collection.Add(stream);
    }
}

internal static class WeatherIcons
{
    public static void Draw(IImageProcessingContext ctx, WeatherIconKind kind, float x, float y, float size)
    {
        switch (kind)
        {
            case WeatherIconKind.Sun:
                DrawSun(ctx, x, y, size);
                break;
            case WeatherIconKind.PartlyCloudy:
                DrawSun(ctx, x, y, size * 0.72f);
                DrawCloud(ctx, x + 8, y + 12, size * 0.78f);
                break;
            case WeatherIconKind.Cloud:
                DrawCloud(ctx, x, y + 6, size);
                break;
            case WeatherIconKind.Rain:
                DrawCloud(ctx, x, y, size * 0.9f);
                DrawRain(ctx, x, y, size);
                break;
            case WeatherIconKind.Snow:
                DrawCloud(ctx, x, y, size * 0.9f);
                DrawSnow(ctx, x, y, size);
                break;
            case WeatherIconKind.Storm:
                DrawCloud(ctx, x, y, size * 0.9f);
                DrawStorm(ctx, x, y, size);
                break;
        }
    }

    private static void DrawSun(IImageProcessingContext ctx, float x, float y, float size)
    {
        var cx = x + (size / 2f);
        var cy = y + (size / 2f);
        var radius = size * 0.22f;
        ctx.Draw(Color.Black, 1.6f, new EllipsePolygon(cx, cy, radius));
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.PI / 4f;
            var inner = radius + 3;
            var outer = radius + 8;
            ctx.DrawLine(
                Color.Black,
                1.5f,
                new PointF(cx + (MathF.Cos(angle) * inner), cy + (MathF.Sin(angle) * inner)),
                new PointF(cx + (MathF.Cos(angle) * outer), cy + (MathF.Sin(angle) * outer)));
        }
    }

    private static void DrawCloud(IImageProcessingContext ctx, float x, float y, float size)
    {
        ctx.Draw(Color.Black, 1.6f, new EllipsePolygon(x + (size * 0.32f), y + (size * 0.42f), size * 0.20f, size * 0.16f));
        ctx.Draw(Color.Black, 1.6f, new EllipsePolygon(x + (size * 0.55f), y + (size * 0.36f), size * 0.24f, size * 0.20f));
        ctx.Draw(Color.Black, 1.6f, new EllipsePolygon(x + (size * 0.74f), y + (size * 0.46f), size * 0.18f, size * 0.14f));
        ctx.DrawLine(Color.Black, 1.6f, new PointF(x + (size * 0.18f), y + (size * 0.58f)), new PointF(x + (size * 0.88f), y + (size * 0.58f)));
    }

    private static void DrawRain(IImageProcessingContext ctx, float x, float y, float size)
    {
        ctx.DrawLine(Color.Black, 1.5f, new PointF(x + (size * 0.32f), y + (size * 0.68f)), new PointF(x + (size * 0.26f), y + (size * 0.88f)));
        ctx.DrawLine(Color.Black, 1.5f, new PointF(x + (size * 0.52f), y + (size * 0.68f)), new PointF(x + (size * 0.46f), y + (size * 0.88f)));
        ctx.DrawLine(Color.Black, 1.5f, new PointF(x + (size * 0.72f), y + (size * 0.68f)), new PointF(x + (size * 0.66f), y + (size * 0.88f)));
    }

    private static void DrawSnow(IImageProcessingContext ctx, float x, float y, float size)
    {
        ctx.Fill(Color.Black, new EllipsePolygon(x + (size * 0.32f), y + (size * 0.78f), 1.6f));
        ctx.Fill(Color.Black, new EllipsePolygon(x + (size * 0.52f), y + (size * 0.84f), 1.6f));
        ctx.Fill(Color.Black, new EllipsePolygon(x + (size * 0.72f), y + (size * 0.78f), 1.6f));
    }

    private static void DrawStorm(IImageProcessingContext ctx, float x, float y, float size)
    {
        ctx.DrawLine(Color.Black, 1.7f, new PointF(x + (size * 0.52f), y + (size * 0.62f)), new PointF(x + (size * 0.40f), y + (size * 0.78f)));
        ctx.DrawLine(Color.Black, 1.7f, new PointF(x + (size * 0.40f), y + (size * 0.78f)), new PointF(x + (size * 0.58f), y + (size * 0.78f)));
        ctx.DrawLine(Color.Black, 1.7f, new PointF(x + (size * 0.58f), y + (size * 0.78f)), new PointF(x + (size * 0.44f), y + (size * 0.96f)));
    }
}
