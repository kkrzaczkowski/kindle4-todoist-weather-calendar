using Azure.Monitor.OpenTelemetry.Exporter;
using KindleDashboard.Configuration;

namespace KindleDashboard.Logging;

internal static class ApplicationInsightsLogging
{
    public static void AddIfConfigured(WebApplicationBuilder builder, DashboardSettings settings)
    {
        if (!settings.ApplicationInsightsEnabled)
        {
            return;
        }

        // Native AOT cannot bind Azure Monitor options from IConfiguration.
        // Set the connection string from the environment instead.
        builder.Services.AddOpenTelemetry()
            .UseAzureMonitorExporter(options =>
            {
                options.ConnectionString = settings.ApplicationInsightsConnectionString;
                options.EnableLiveMetrics = false;
            });
    }

    public static void RegisterUnhandledExceptionLogging(ILogger logger)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                logger.LogCritical(exception, "Unhandled exception. Terminating={Terminating}", args.IsTerminating);
                return;
            }

            logger.LogCritical("Unhandled non-exception failure. Terminating={Terminating}", args.IsTerminating);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            logger.LogError(args.Exception, "Unobserved task exception");
        };
    }
}
