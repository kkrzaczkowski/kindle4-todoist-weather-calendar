using KindleDashboard.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Processing;

namespace KindleDashboard.Rendering;

internal static class WeatherIcons
{
    private const float Stroke = 2.2f;

    public static void Draw(IImageProcessingContext ctx, WeatherIconKind kind, float x, float y, float size)
    {
        switch (kind)
        {
            case WeatherIconKind.Sun:
                DrawSun(ctx, x, y, size);
                break;
            case WeatherIconKind.PartlyCloudy:
                DrawSun(ctx, x - (size * 0.06f), y - (size * 0.04f), size * 0.72f);
                DrawCloud(ctx, x + (size * 0.08f), y + (size * 0.22f), size * 0.92f);
                break;
            case WeatherIconKind.Cloud:
                DrawCloud(ctx, x, y + (size * 0.12f), size);
                break;
            case WeatherIconKind.Rain:
                DrawCloud(ctx, x, y, size * 0.92f);
                DrawRain(ctx, x, y, size, drops: 3, length: 0.22f);
                break;
            case WeatherIconKind.Drizzle:
                DrawCloud(ctx, x, y, size * 0.92f);
                DrawDrizzle(ctx, x, y, size);
                break;
            case WeatherIconKind.Snow:
                DrawCloud(ctx, x, y, size * 0.92f);
                DrawSnow(ctx, x, y, size);
                break;
            case WeatherIconKind.Storm:
                DrawCloud(ctx, x, y, size * 0.92f);
                DrawStorm(ctx, x, y, size);
                break;
            case WeatherIconKind.Fog:
                DrawFog(ctx, x, y, size);
                break;
            default:
                DrawFallback(ctx, x, y, size);
                break;
        }
    }

    public static void DrawDrop(IImageProcessingContext ctx, float x, float y, float height)
    {
        System.Numerics.Vector2 V(float nx, float ny) => new(x + (nx * height), y + (ny * height));

        var builder = new PathBuilder();
        builder.MoveTo(V(0.36f, 0f));
        builder.CubicBezierTo(V(0.44f, 0.24f), V(0.72f, 0.42f), V(0.72f, 0.66f));
        builder.CubicBezierTo(V(0.72f, 1.11f), V(0f, 1.11f), V(0f, 0.66f));
        builder.CubicBezierTo(V(0f, 0.42f), V(0.28f, 0.24f), V(0.36f, 0f));
        builder.CloseFigure();
        ctx.Fill(Color.Black, builder.Build());
    }

    private static void DrawSun(IImageProcessingContext ctx, float x, float y, float size)
    {
        var cx = x + (size / 2f);
        var cy = y + (size / 2f);
        var radius = size * 0.20f;
        ctx.Draw(Color.Black, Stroke, new EllipsePolygon(cx, cy, radius));

        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.PI / 4f;
            var inner = radius + (size * 0.08f);
            var outer = radius + (size * 0.22f);
            ctx.DrawLine(
                Color.Black,
                Stroke,
                new PointF(cx + (MathF.Cos(angle) * inner), cy + (MathF.Sin(angle) * inner)),
                new PointF(cx + (MathF.Cos(angle) * outer), cy + (MathF.Sin(angle) * outer)));
        }
    }

    private static void DrawCloud(IImageProcessingContext ctx, float x, float y, float size)
    {
        var path = BuildCloud(x, y, size);
        ctx.Fill(Color.White, path);
        ctx.Draw(Color.Black, Stroke, path);
    }

    private static IPath BuildCloud(float x, float y, float size)
    {
        PointF P(float nx, float ny) => new(x + (nx * size), y + (ny * size));
        System.Numerics.Vector2 V(float nx, float ny) => new(x + (nx * size), y + (ny * size));

        var builder = new PathBuilder();
        builder.MoveTo(P(0.22f, 0.62f));
        builder.CubicBezierTo(V(0.06f, 0.62f), V(0.04f, 0.42f), V(0.22f, 0.40f));
        builder.CubicBezierTo(V(0.26f, 0.22f), V(0.46f, 0.16f), V(0.54f, 0.30f));
        builder.CubicBezierTo(V(0.62f, 0.16f), V(0.84f, 0.20f), V(0.84f, 0.38f));
        builder.CubicBezierTo(V(0.98f, 0.40f), V(0.98f, 0.62f), V(0.80f, 0.62f));
        builder.LineTo(P(0.22f, 0.62f));
        builder.CloseFigure();
        return builder.Build();
    }

    private static void DrawRain(IImageProcessingContext ctx, float x, float y, float size, int drops, float length)
    {
        var startY = y + (size * 0.68f);
        var endY = startY + (size * length);
        for (var i = 0; i < drops; i++)
        {
            var dropX = x + (size * (0.30f + (i * 0.20f)));
            ctx.DrawLine(
                Color.Black,
                Stroke,
                new PointF(dropX, startY),
                new PointF(dropX - (size * 0.06f), endY));
        }
    }

    private static void DrawDrizzle(IImageProcessingContext ctx, float x, float y, float size)
    {
        var radius = size * 0.035f;
        for (var row = 0; row < 2; row++)
        {
            for (var col = 0; col < 3; col++)
            {
                var dropX = x + (size * (0.30f + (col * 0.20f) + (row * 0.06f)));
                var dropY = y + (size * (0.72f + (row * 0.12f)));
                ctx.Fill(Color.Black, new EllipsePolygon(dropX, dropY, radius));
            }
        }
    }

    private static void DrawSnow(IImageProcessingContext ctx, float x, float y, float size)
    {
        DrawFlake(ctx, x + (size * 0.30f), y + (size * 0.80f), size * 0.09f);
        DrawFlake(ctx, x + (size * 0.52f), y + (size * 0.86f), size * 0.09f);
        DrawFlake(ctx, x + (size * 0.74f), y + (size * 0.80f), size * 0.09f);
    }

    private static void DrawFlake(IImageProcessingContext ctx, float cx, float cy, float radius)
    {
        for (var i = 0; i < 3; i++)
        {
            var angle = i * MathF.PI / 3f;
            ctx.DrawLine(
                Color.Black,
                1.8f,
                new PointF(cx + (MathF.Cos(angle) * radius), cy + (MathF.Sin(angle) * radius)),
                new PointF(cx - (MathF.Cos(angle) * radius), cy - (MathF.Sin(angle) * radius)));
        }
    }

    private static void DrawStorm(IImageProcessingContext ctx, float x, float y, float size)
    {
        var bolt = new Polygon(
        [
            new PointF(x + (size * 0.54f), y + (size * 0.58f)),
            new PointF(x + (size * 0.38f), y + (size * 0.78f)),
            new PointF(x + (size * 0.50f), y + (size * 0.78f)),
            new PointF(x + (size * 0.40f), y + (size * 0.98f)),
            new PointF(x + (size * 0.68f), y + (size * 0.72f)),
            new PointF(x + (size * 0.54f), y + (size * 0.72f))
        ]);
        ctx.Fill(Color.Black, bolt);
    }

    private static void DrawFog(IImageProcessingContext ctx, float x, float y, float size)
    {
        DrawCloud(ctx, x, y - (size * 0.04f), size * 0.86f);
        for (var i = 0; i < 3; i++)
        {
            var lineY = y + (size * (0.70f + (i * 0.10f)));
            var inset = i == 1 ? size * 0.08f : size * 0.16f;
            ctx.DrawLine(
                Color.Black,
                Stroke,
                new PointF(x + inset, lineY),
                new PointF(x + size - inset, lineY));
        }
    }

    private static void DrawFallback(IImageProcessingContext ctx, float x, float y, float size)
    {
        var cx = x + (size / 2f);
        var cy = y + (size / 2f);
        ctx.Draw(Color.Black, Stroke, new EllipsePolygon(cx, cy, size * 0.36f));
        ctx.DrawLine(Color.Black, Stroke, new PointF(cx, cy - (size * 0.16f)), new PointF(cx, cy + (size * 0.06f)));
        ctx.Fill(Color.Black, new EllipsePolygon(cx, cy + (size * 0.18f), size * 0.035f));
    }
}
