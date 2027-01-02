using KindleDashboard.Configuration;
using KindleDashboard.Json;
using KindleDashboard.Logging;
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

ApplicationInsightsLogging.AddIfConfigured(builder, settings);

builder.Services.AddSingleton(settings);
builder.Services.AddSingleton<DashboardRenderer>();
builder.Services.AddSingleton<DashboardService>();
builder.Services.AddHttpClient<WeatherClient>(client => ConfigureHttpClient(client));
builder.Services.AddHttpClient<GoogleCalendarClient>(client => ConfigureHttpClient(client));
builder.Services.AddHttpClient<TodoistClient>(client => ConfigureHttpClient(client));

var app = builder.Build();
var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("KindleDashboard");

ApplicationInsightsLogging.RegisterUnhandledExceptionLogging(logger);

if (settings.ApplicationInsightsEnabled)
{
    logger.LogInformation("Azure Application Insights logging is enabled");
}
else
{
    logger.LogInformation("Azure Application Insights logging is disabled because APPLICATIONINSIGHTS_CONNECTION_STRING is not set");
}

logger.LogInformation(
    "External integrations configured: weather=Open-Meteo, googleCalendar={GoogleConfigured}, todoist={TodoistConfigured}",
    !string.IsNullOrWhiteSpace(settings.GoogleCredentialsJson),
    !string.IsNullOrWhiteSpace(settings.TodoistApiToken));

app.Use(async (context, next) =>
{
    try
    {
        await next(context).ConfigureAwait(false);
    }
    catch (Exception ex)
    {
        logger.LogError(
            ex,
            "Unhandled exception while processing {Method} {Path}",
            context.Request.Method,
            context.Request.Path.Value);
        throw;
    }
});

app.MapGet("/health", (ILoggerFactory loggerFactory) =>
{
    loggerFactory.CreateLogger("KindleDashboard.Health")
        .LogInformation("Health endpoint request received");
    return Results.Json(new HealthResponse { Status = "ok" }, CamelCaseJsonContext.Default.HealthResponse);
});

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
