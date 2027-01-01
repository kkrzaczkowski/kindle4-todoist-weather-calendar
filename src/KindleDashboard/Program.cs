using KindleDashboard.Configuration;
using KindleDashboard.Json;
using KindleDashboard.Models;
using KindleDashboard.Rendering;
using KindleDashboard.Services;

var builder = WebApplication.CreateSlimBuilder(args);
var settings = DashboardSettings.FromEnvironment();

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{settings.Port}");
}

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, CamelCaseJsonContext.Default);
});

builder.Services.AddSingleton(settings);
builder.Services.AddSingleton<DashboardRenderer>();
builder.Services.AddSingleton<DashboardService>();
builder.Services.AddHttpClient<WeatherClient>(client => ConfigureHttpClient(client));
builder.Services.AddHttpClient<GoogleCalendarClient>(client => ConfigureHttpClient(client));
builder.Services.AddHttpClient<TodoistClient>(client => ConfigureHttpClient(client));

var app = builder.Build();

app.MapGet("/health", () => Results.Json(new HealthResponse { Status = "ok" }, CamelCaseJsonContext.Default.HealthResponse));

app.MapGet("/dashboard", async (HttpContext context, DashboardService dashboard, CancellationToken cancellationToken) =>
{
    var battery = BatteryParser.Parse(context.Request.Query["batt"].ToString());
    var png = await dashboard.RenderPngAsync(battery, cancellationToken).ConfigureAwait(false);
    context.Response.Headers.CacheControl = "no-store";
    return Results.File(png, "image/png");
});

app.Run();

static void ConfigureHttpClient(HttpClient client)
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("kindle4-todoist-weather-calendar/1.0");
}
