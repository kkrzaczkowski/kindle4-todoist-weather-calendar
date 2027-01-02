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
    internal const int Margin = 12;
    internal const int CardGap = 8;
    internal const int HeaderHeight = 138;
    internal const int TitleBarHeight = 28;

    private const int Border = 2;
    private const int Padding = 14;
    private const int ContentTop = TitleBarHeight + 6;
    private const int ContentBottom = 8;
    private const int CardWidth = Width - (Margin * 2);
    private const int WeatherColumnWidth = 188;
    private const float MessageSize = 17f;
    private const int CardsTop = Margin + HeaderHeight + CardGap;

    private static readonly Color Ink = Color.Black;
    private static readonly Color Paper = Color.White;
    private static readonly Color SecondaryInk = Color.FromRgb(0x44, 0x44, 0x44);
    private static readonly Color Rule = Color.FromRgb(0x99, 0x99, 0x99);

    private readonly FontFamily _family;
    private readonly Font _titleFont;
    private readonly Font _weekdayFont;
    private readonly Font _dateFont;
    private readonly Font _valueFont;
    private readonly Font _smallFont;
    private readonly Font _labelFont;

    public DashboardRenderer()
    {
        // Both files belong to the "Noto Sans" family, so the weight must be requested explicitly.
        var collection = new FontCollection();
        _family = LoadFamily(collection, "KindleDashboard.Fonts.NotoSans-Regular.ttf");
        LoadFamily(collection, "KindleDashboard.Fonts.NotoSans-Bold.ttf");
        _titleFont = Bold(17);
        _weekdayFont = Bold(25);
        _dateFont = Regular(17);
        _valueFont = Bold(15);
        _smallFont = Regular(14);
        _labelFont = Regular(13);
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
        DrawHeader(ctx, snapshot);

        IReadOnlyList<CalendarDateGroup> dates = snapshot.Calendar.Success
            ? CalendarEventSelector.GroupByDate(snapshot.Calendar.Events, timeZone)
            : [];
        var tasks = TaskGroups(snapshot.Tasks);

        const int chrome = ContentTop + ContentBottom;
        const int available = Height - Margin - CardsTop - CardGap - (chrome * 2);
        var layout = DashboardLayout.Plan(
            available,
            dates.Select(date => date.Events.Count).ToArray(),
            tasks.Select(group => group.Items.Count).ToArray());

        var calendarHeight = layout.CalendarContentHeight + chrome;
        DrawCalendar(ctx, snapshot.Calendar, dates, layout, timeZone, CardsTop, calendarHeight);

        var tasksTop = CardsTop + calendarHeight + CardGap;
        DrawTasks(ctx, snapshot.Tasks, tasks, layout, tasksTop, Height - Margin - tasksTop);
    }

    private void DrawHeader(IImageProcessingContext ctx, DashboardSnapshot snapshot)
    {
        const int today = Margin;
        const int tomorrow = today + WeatherColumnWidth;
        const int date = tomorrow + WeatherColumnWidth;
        const int bodyTop = Margin + TitleBarHeight;
        const int bodyHeight = HeaderHeight - TitleBarHeight;

        DrawCard(ctx, Margin, HeaderHeight);
        FillRect(ctx, Ink, date, bodyTop, 1, bodyHeight);
        DrawBarDivider(ctx, date);

        if (snapshot.Weather.Success)
        {
            FillRect(ctx, Ink, tomorrow, bodyTop, 1, bodyHeight);
            DrawBarDivider(ctx, tomorrow);
            DrawWeatherColumn(ctx, "Dziś", snapshot.Weather.Today, today, bodyTop);
            DrawWeatherColumn(ctx, "Jutro", snapshot.Weather.Tomorrow, tomorrow, bodyTop);
        }
        else
        {
            DrawBarTitle(ctx, "Pogoda", today + WeatherColumnWidth);
            DrawMessage(
                ctx,
                snapshot.Weather.Error ?? "Nie udało się pobrać pogody",
                isError: true,
                Regular(MessageSize),
                today,
                bodyTop,
                WeatherColumnWidth * 2,
                bodyHeight);
        }

        DrawBattery(ctx, snapshot.BatteryPercent);
        DrawDateColumn(ctx, snapshot, date, bodyTop);
    }

    private void DrawWeatherColumn(IImageProcessingContext ctx, string title, WeatherDay day, int x, int top)
    {
        const float iconSize = 54f;
        const float iconGap = 10f;
        const float maxWidth = WeatherColumnWidth - 16;
        var center = x + (WeatherColumnWidth / 2f);

        DrawBarTitle(ctx, title, center);

        var temperature = FormatHighLow(day.HighC, day.LowC);
        var temperatureFont = FitBold(temperature, 23, maxWidth - iconSize - iconGap);
        var textWidth = MeasureWidth(temperature, temperatureFont);
        var left = center - ((iconSize + iconGap + textWidth) / 2f);
        var textLeft = left + iconSize + iconGap;

        WeatherIcons.Draw(ctx, WeatherCodes.ToIcon(day.WeatherCode), left, top + 7, iconSize);
        DrawText(ctx, temperature, temperatureFont, Ink, textLeft, top + 23);

        var precipitation = day.PrecipitationProbability is int value ? $"{value}%" : "—";
        WeatherIcons.DrawDrop(ctx, textLeft + 1, top + 40, 15);
        DrawText(ctx, precipitation, _valueFont, Ink, textLeft + 17, top + 48);

        const int conditionCenter = 84;
        const int lineHeight = 17;
        var lines = Wrap(DisplayText.Clean(day.Condition, _smallFont), _smallFont, maxWidth, 2);
        var lineY = top + conditionCenter - ((lines.Count - 1) * lineHeight / 2f);
        foreach (var line in lines)
        {
            DrawText(ctx, line, _smallFont, Ink, center, lineY, HorizontalAlignment.Center);
            lineY += lineHeight;
        }
    }

    private void DrawDateColumn(IImageProcessingContext ctx, DashboardSnapshot snapshot, int x, int top)
    {
        const int width = Width - Margin - (Margin + (WeatherColumnWidth * 2));
        const float inner = width - (Padding * 2);
        var center = x + (width / 2f);

        var weekday = PolishDateFormatter.FormatWeekday(snapshot.LocalNow);
        DrawText(ctx, weekday, FitBold(weekday, _weekdayFont.Size, inner), Ink, center, top + 19, HorizontalAlignment.Center);
        DrawText(ctx, PolishDateFormatter.FormatDayMonthYear(snapshot.LocalNow), _dateFont, Ink, center, top + 44, HorizontalAlignment.Center);

        FillRect(ctx, Rule, x + Padding, top + 61, width - (Padding * 2), 1);

        var sunrise = snapshot.Weather.Success ? snapshot.Weather.Sunrise ?? "—" : "—";
        var sunset = snapshot.Weather.Success ? snapshot.Weather.Sunset ?? "—" : "—";
        DrawSunTime(ctx, "Wschód", sunrise, center - (inner / 4f), top);
        DrawSunTime(ctx, "Zachód", sunset, center + (inner / 4f), top);
    }

    private void DrawSunTime(IImageProcessingContext ctx, string label, string value, float center, int top)
    {
        DrawText(ctx, label, _labelFont, Ink, center, top + 74, HorizontalAlignment.Center);
        DrawText(ctx, value, _valueFont, Ink, center, top + 92, HorizontalAlignment.Center);
    }

    private void DrawBattery(IImageProcessingContext ctx, int? percent)
    {
        const int bodyWidth = 24;
        const int bodyHeight = 12;
        const float centerY = Margin + (TitleBarHeight / 2f);

        var label = BatteryParser.Format(percent);
        var right = Width - Margin - Padding;
        DrawText(ctx, label, _valueFont, Paper, right, centerY, HorizontalAlignment.Right);

        var x = (int)MathF.Round(right - MeasureWidth(label, _valueFont)) - bodyWidth - 10;
        const int y = Margin + ((TitleBarHeight - bodyHeight) / 2);
        FillRect(ctx, Paper, x, y, bodyWidth, bodyHeight);
        FillRect(ctx, Paper, x + bodyWidth, y + 3, 3, bodyHeight - 6);
        FillRect(ctx, Ink, x + 2, y + 2, bodyWidth - 4, bodyHeight - 4);
        if (percent is int value)
        {
            var fill = (int)MathF.Round(Math.Clamp(value, 0, 100) / 100f * (bodyWidth - 6));
            FillRect(ctx, Paper, x + 3, y + 3, fill, bodyHeight - 6);
        }
    }

    private void DrawCalendar(
        IImageProcessingContext ctx,
        CalendarSection calendar,
        IReadOnlyList<CalendarDateGroup> dates,
        DashboardLayout layout,
        TimeZoneInfo timeZone,
        int top,
        int height)
    {
        DrawCard(ctx, top, height);
        DrawSectionTitle(ctx, "Kalendarz", calendar.Events.Count - layout.VisibleEvents, top);

        if (dates.Count == 0)
        {
            DrawSectionMessage(
                ctx,
                calendar.Success ? "Brak nadchodzących wydarzeń" : calendar.Error ?? "Nie udało się pobrać kalendarza",
                !calendar.Success,
                top,
                height);
            return;
        }

        var density = layout.Density;
        var body = Regular(density.BodySize);
        var heading = Bold(density.BodySize);
        const int left = Margin + Padding;
        const int right = Width - Margin - Padding;

        var visible = dates.SelectMany(date => date.Events).Take(layout.VisibleEvents);
        var titleLeft = left + MathF.Ceiling(visible.Max(item => MeasureWidth(FormatEventTime(item, timeZone), body))) + 14;

        var y = top + ContentTop;
        var remaining = layout.VisibleEvents;
        foreach (var date in dates)
        {
            if (remaining == 0)
            {
                break;
            }

            if (remaining < layout.VisibleEvents)
            {
                y = DrawGroupRule(ctx, y, density);
            }

            DrawText(ctx, PolishDateFormatter.FormatCalendarHeader(date.Date), heading, Ink, left, y + (density.HeadingHeight / 2f));
            y += density.HeadingHeight;

            foreach (var item in date.Events.Take(remaining))
            {
                var centerY = y + (density.RowHeight / 2f);
                var title = CleanOr(item.Title, body, "(bez tytułu)");
                DrawText(ctx, FormatEventTime(item, timeZone), body, Ink, left, centerY);
                DrawText(ctx, Truncate(title, body, right - titleLeft), body, Ink, titleLeft, centerY);
                y += density.RowHeight;
                remaining--;
            }
        }
    }

    private void DrawTasks(
        IImageProcessingContext ctx,
        TodoistSection tasks,
        IReadOnlyList<TaskGroup> groups,
        DashboardLayout layout,
        int top,
        int height)
    {
        DrawCard(ctx, top, height);
        DrawSectionTitle(ctx, "Zadania", 0, top);

        if (groups.Count == 0)
        {
            DrawSectionMessage(
                ctx,
                tasks.Success ? "Brak zadań" : tasks.Error ?? "Nie udało się pobrać zadań",
                !tasks.Success,
                top,
                height);
            return;
        }

        var density = layout.Density;
        var heading = Bold(density.BodySize);
        var note = Regular(density.BodySize - 2);
        const int left = Margin + Padding;
        const int right = Width - Margin - Padding;

        var y = top + ContentTop;
        for (var i = 0; i < groups.Count; i++)
        {
            if (i > 0)
            {
                y = DrawGroupRule(ctx, y, density);
            }

            var group = groups[i];
            var hidden = group.Remaining + group.Items.Count - layout.VisibleTasks[i];
            var centerY = y + (density.HeadingHeight / 2f);
            DrawText(ctx, group.Title, heading, Ink, left, centerY);
            if (group.Items.Count == 0 && hidden == 0)
            {
                DrawText(ctx, "brak", note, SecondaryInk, right, centerY, HorizontalAlignment.Right);
            }
            else if (hidden > 0)
            {
                DrawText(ctx, $"i jeszcze {hidden}", note, SecondaryInk, right, centerY, HorizontalAlignment.Right);
            }

            y += density.HeadingHeight;
            foreach (var task in group.Items.Take(layout.VisibleTasks[i]))
            {
                DrawTask(ctx, task, density, note, left, right, y);
                y += density.RowHeight;
            }
        }
    }

    private void DrawTask(
        IImageProcessingContext ctx,
        TodoistTaskItem task,
        Density density,
        Font projectFont,
        int left,
        int right,
        int y)
    {
        const int box = 10;
        const int gap = 16;
        var body = Regular(density.BodySize);
        var centerY = y + (density.RowHeight / 2f);

        var boxTop = y + ((density.RowHeight - box) / 2) + 1;
        FillRect(ctx, Ink, left, boxTop, box, box);
        FillRect(ctx, Paper, left + 1, boxTop + 1, box - 2, box - 2);

        var textLeft = left + box + 9;
        var textRight = (float)right;
        var content = CleanOr(task.Content, body, "(bez nazwy)");
        var project = DisplayText.Clean(task.ProjectName, projectFont);
        if (project.Length > 0)
        {
            // The project name takes what the task leaves over, but never less than a readable minimum.
            var available = textRight - textLeft;
            var projectWidth = Math.Max(available * 0.22f, available - gap - MathF.Ceiling(MeasureWidth(content, body)));
            project = Truncate(project, projectFont, projectWidth);
            DrawText(ctx, project, projectFont, SecondaryInk, right, centerY, HorizontalAlignment.Right);
            textRight -= MeasureWidth(project, projectFont) + gap;
        }

        DrawText(ctx, Truncate(content, body, textRight - textLeft), body, Ink, textLeft, centerY);
    }

    private static IReadOnlyList<TaskGroup> TaskGroups(TodoistSection tasks)
    {
        if (!tasks.Success || tasks.Past.Count + tasks.Today.Count + tasks.Future.Count == 0)
        {
            return [];
        }

        return
        [
            new TaskGroup("Zaległe", tasks.Past, tasks.PastRemaining),
            new TaskGroup("Dziś", tasks.Today, tasks.TodayRemaining),
            new TaskGroup("Przyszłe", tasks.Future, tasks.FutureRemaining)
        ];
    }

    private static void DrawCard(IImageProcessingContext ctx, int top, int height)
    {
        FillRect(ctx, Ink, Margin, top, CardWidth, height);
        FillRect(
            ctx,
            Paper,
            Margin + Border,
            top + TitleBarHeight,
            CardWidth - (Border * 2),
            height - TitleBarHeight - Border);
    }

    private static void DrawBarDivider(IImageProcessingContext ctx, int x)
        => FillRect(ctx, Paper, x, Margin + 6, 1, TitleBarHeight - 12);

    private void DrawBarTitle(IImageProcessingContext ctx, string title, float center)
        => DrawText(ctx, title, _titleFont, Paper, center, Margin + (TitleBarHeight / 2f), HorizontalAlignment.Center);

    private void DrawSectionTitle(IImageProcessingContext ctx, string title, int hidden, int top)
    {
        var centerY = top + (TitleBarHeight / 2f);
        DrawText(ctx, title, _titleFont, Paper, Width / 2f, centerY, HorizontalAlignment.Center);
        if (hidden > 0)
        {
            DrawText(ctx, $"i jeszcze {hidden}", _smallFont, Paper, Width - Margin - Padding, centerY, HorizontalAlignment.Right);
        }
    }

    private void DrawSectionMessage(IImageProcessingContext ctx, string text, bool isError, int top, int height)
        => DrawMessage(ctx, text, isError, Regular(MessageSize), Margin, top + TitleBarHeight, CardWidth, height - TitleBarHeight);

    private static void DrawMessage(
        IImageProcessingContext ctx,
        string text,
        bool isError,
        Font font,
        int x,
        int top,
        int width,
        int height)
    {
        const float iconSize = 34f;
        const float iconGap = 8f;
        var iconSpace = isError ? iconSize + iconGap : 0f;
        var lineHeight = MathF.Round(font.Size * 1.3f);
        var lines = Wrap(DisplayText.Clean(text, font), font, width - (Padding * 2) - iconSpace, 2);
        if (lines.Count == 0)
        {
            return;
        }

        var textWidth = lines.Max(line => MeasureWidth(line, font));
        var left = x + ((width - iconSpace - textWidth) / 2f);
        var centerY = top + (height / 2f);
        if (isError)
        {
            WeatherIcons.Draw(ctx, WeatherIconKind.Fallback, left, centerY - (iconSize / 2f), iconSize);
        }

        var y = centerY - ((lines.Count - 1) * lineHeight / 2f);
        foreach (var line in lines)
        {
            DrawText(ctx, line, font, Ink, left + iconSpace, y);
            y += lineHeight;
        }
    }

    private static int DrawGroupRule(IImageProcessingContext ctx, int y, Density density)
    {
        FillRect(ctx, Rule, Margin + Padding, y + (density.GroupGap / 2), CardWidth - (Padding * 2), 1);
        return y + density.GroupGap;
    }

    private static List<string> Wrap(string text, Font font, float width, int maxLines)
    {
        var lines = new List<string>();
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = lines.Count == 0 ? word : $"{lines[^1]} {word}";
            if (lines.Count > 0 && (lines.Count == maxLines || MeasureWidth(candidate, font) <= width))
            {
                lines[^1] = candidate;
            }
            else
            {
                lines.Add(word);
            }
        }

        for (var i = 0; i < lines.Count; i++)
        {
            lines[i] = Truncate(lines[i], font, width);
        }

        return lines;
    }

    private static void FillRect(IImageProcessingContext ctx, Color color, int x, int y, int width, int height)
    {
        if (width > 0 && height > 0)
        {
            ctx.Fill(color, new RectangleF(x, y, width, height));
        }
    }

    private static void DrawText(
        IImageProcessingContext ctx,
        string text,
        Font font,
        Color color,
        float x,
        float centerY,
        HorizontalAlignment alignment = HorizontalAlignment.Left)
        => ctx.DrawText(
            new RichTextOptions(font)
            {
                Origin = new PointF(x, centerY),
                HorizontalAlignment = alignment,
                VerticalAlignment = VerticalAlignment.Center
            },
            text,
            color);

    private static float MeasureWidth(string text, Font font)
        => TextMeasurer.MeasureAdvance(text, new TextOptions(font)).Width;

    private static string Truncate(string text, Font font, float maxWidth)
    {
        if (MeasureWidth(text, font) <= maxWidth)
        {
            return text;
        }

        const string ellipsis = "…";
        var length = text.Length;
        while (length > 1 && MeasureWidth(text[..length].TrimEnd() + ellipsis, font) > maxWidth)
        {
            length--;
        }

        if (char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length].TrimEnd() + ellipsis;
    }

    private static string CleanOr(string text, Font font, string fallback)
    {
        var cleaned = DisplayText.Clean(text, font);
        return cleaned.Length > 0 ? cleaned : fallback;
    }

    private static string FormatEventTime(CalendarEventItem item, TimeZoneInfo timeZone)
        => item.AllDay
            ? "cały dzień"
            : PolishDateFormatter.FormatTime(TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.Start, timeZone).DateTime));

    private static string FormatHighLow(double? high, double? low)
        => $"{FormatTemp(high)} / {FormatTemp(low)}";

    private static string FormatTemp(double? value)
    {
        if (value is not double temp)
        {
            return "—";
        }

        // Adding zero turns -0 into 0, which would otherwise print as "-0".
        var rounded = Math.Round(temp, MidpointRounding.AwayFromZero) + 0.0;
        return $"{rounded.ToString("0", CultureInfo.InvariantCulture)}°";
    }

    private Font Regular(float size) => _family.CreateFont(size, FontStyle.Regular);

    private Font Bold(float size) => _family.CreateFont(size, FontStyle.Bold);

    private Font FitBold(string text, float size, float maxWidth)
    {
        var width = MeasureWidth(text, Bold(size));
        return Bold(width <= maxWidth ? size : MathF.Floor(size * maxWidth / width * 2f) / 2f);
    }

    private static FontFamily LoadFamily(FontCollection collection, string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Brak osadzonej czcionki {resourceName}.");
        return collection.Add(stream);
    }

    private sealed record TaskGroup(string Title, IReadOnlyList<TodoistTaskItem> Items, int Remaining);
}
