using System.Globalization;
using System.Reflection;
using KindleDashboard.Models;
using KindleDashboard.Services;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace KindleDashboard.Rendering;

internal sealed class DashboardRenderer
{
    public const int Width = 600;
    public const int Height = 800;
    private const int Margin = 24;

    private readonly Font _dateFont;
    private readonly Font _sectionFont;
    private readonly Font _bodyFont;
    private readonly Font _smallFont;
    private readonly Font _tempFont;

    public DashboardRenderer()
    {
        var collection = new FontCollection();
        var regular = LoadFamily(collection, "KindleDashboard.Fonts.NotoSans-Regular.ttf");
        var bold = LoadFamily(collection, "KindleDashboard.Fonts.NotoSans-Bold.ttf");
        _dateFont = bold.CreateFont(26);
        _sectionFont = bold.CreateFont(18);
        _bodyFont = regular.CreateFont(18);
        _smallFont = regular.CreateFont(16);
        _tempFont = bold.CreateFont(42);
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
        var y = Margin;
        var contentWidth = Width - (Margin * 2);
        var today = DateOnly.FromDateTime(snapshot.LocalNow.DateTime);

        var dateText = PolishDateFormatter.FormatLongDate(snapshot.LocalNow);
        DrawText(ctx, dateText, _dateFont, Margin, y);
        var battery = $"Bateria: {BatteryParser.Format(snapshot.BatteryPercent)}";
        var batteryWidth = MeasureWidth(battery, _bodyFont);
        DrawText(ctx, battery, _bodyFont, Width - Margin - batteryWidth, y + 6);
        y += 42;
        DrawRule(ctx, y);
        y += 16;

        y = DrawWeather(ctx, snapshot.Weather, y, contentWidth);
        y += 8;
        DrawRule(ctx, y);
        y += 16;

        y = DrawCalendar(ctx, snapshot.Calendar, today, timeZone, y, contentWidth);
        y += 8;
        DrawRule(ctx, y);
        y += 16;

        DrawTasks(ctx, snapshot.Tasks, today, y, contentWidth);
    }

    private int DrawWeather(IImageProcessingContext ctx, WeatherSection weather, int y, int contentWidth)
    {
        DrawText(ctx, $"Pogoda · {weather.LocationName}", _sectionFont, Margin, y);
        y += 28;

        if (!weather.Success)
        {
            DrawText(ctx, weather.Error ?? "Nie udało się pobrać pogody", _bodyFont, Margin, y);
            return y + 28;
        }

        var temp = FormatTemp(weather.CurrentTemperatureC);
        DrawText(ctx, temp, _tempFont, Margin, y);
        var tempWidth = MeasureWidth(temp, _tempFont);
        var condition = weather.CurrentCondition ?? "Warunki nieznane";
        DrawText(ctx, Truncate(condition, _bodyFont, contentWidth - tempWidth - 16), _bodyFont, Margin + tempWidth + 16, y + 16);
        y += 52;

        var todayRange = $"Dziś: {FormatTemp(weather.TodayHighC)} / {FormatTemp(weather.TodayLowC)}";
        DrawText(ctx, todayRange, _bodyFont, Margin, y);
        y += 26;

        var tomorrow = $"Jutro: {FormatTemp(weather.TomorrowHighC)} / {FormatTemp(weather.TomorrowLowC)}, {weather.TomorrowCondition}";
        DrawText(ctx, Truncate(tomorrow, _bodyFont, contentWidth), _bodyFont, Margin, y);
        return y + 28;
    }

    private int DrawCalendar(
        IImageProcessingContext ctx,
        CalendarSection calendar,
        DateOnly today,
        TimeZoneInfo timeZone,
        int y,
        int contentWidth)
    {
        DrawText(ctx, "Kalendarz", _sectionFont, Margin, y);
        y += 28;

        if (!calendar.Success)
        {
            DrawText(ctx, calendar.Error ?? "Nie udało się pobrać kalendarza", _bodyFont, Margin, y);
            return y + 28;
        }

        if (calendar.Events.Count == 0)
        {
            DrawText(ctx, "Brak nadchodzących wydarzeń", _bodyFont, Margin, y);
            return y + 28;
        }

        foreach (var item in calendar.Events)
        {
            var localStart = TimeZoneInfo.ConvertTime(item.Start, timeZone);
            var when = PolishDateFormatter.FormatEventWhen(new CalendarEventDisplay(
                today,
                DateOnly.FromDateTime(localStart.DateTime),
                TimeOnly.FromDateTime(localStart.DateTime),
                item.AllDay));
            var line = $"{when}  {item.Title}";
            DrawText(ctx, Truncate(line, _smallFont, contentWidth), _smallFont, Margin, y);
            y += 24;
        }

        return y + 4;
    }

    private int DrawTasks(IImageProcessingContext ctx, TodoistSection tasks, DateOnly today, int y, int contentWidth)
    {
        DrawText(ctx, "Zadania na dziś", _sectionFont, Margin, y);
        y += 28;

        if (!tasks.Success)
        {
            DrawText(ctx, tasks.Error ?? "Nie udało się pobrać zadań", _bodyFont, Margin, y);
            return y + 28;
        }

        if (tasks.VisibleTasks.Count == 0)
        {
            DrawText(ctx, "Brak zadań na dziś", _bodyFont, Margin, y);
            return y + 28;
        }

        foreach (var task in tasks.VisibleTasks)
        {
            var prefix = task.Overdue ? "zaległe" : (task.DueTime is TimeOnly time ? PolishDateFormatter.FormatTime(time) : "dziś");
            if (task.Overdue && task.DueDate != today)
            {
                prefix = $"zaległe {PolishDateFormatter.FormatShortDate(task.DueDate)}";
            }

            var line = $"☐ {prefix}  {task.Content}";
            DrawText(ctx, Truncate(line, _smallFont, contentWidth), _smallFont, Margin, y);
            y += 24;
        }

        if (tasks.RemainingCount > 0)
        {
            DrawText(ctx, $"i jeszcze {tasks.RemainingCount}", _smallFont, Margin, y);
            y += 24;
        }

        return y;
    }

    private static void DrawText(IImageProcessingContext ctx, string text, Font font, float x, float y)
        => ctx.DrawText(text, font, Color.Black, new PointF(x, y));

    private static void DrawRule(IImageProcessingContext ctx, int y)
        => ctx.Fill(Color.Black, new RectangleF(Margin, y, Width - (Margin * 2), 2));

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

    private static string FormatTemp(double? value)
    {
        if (value is not double temp)
        {
            return "—";
        }

        var rounded = Math.Round(temp, MidpointRounding.AwayFromZero);
        return $"{rounded.ToString("0", CultureInfo.InvariantCulture)}°C";
    }

    private static FontFamily LoadFamily(FontCollection collection, string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Brak osadzonej czcionki {resourceName}.");
        return collection.Add(stream);
    }
}
