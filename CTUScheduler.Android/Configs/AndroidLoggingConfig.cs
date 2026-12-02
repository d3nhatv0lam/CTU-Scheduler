using System;
using CTUScheduler.Core.Helpers;
using Serilog;
using Serilog.Enrichers.ShortTypeName;
using Serilog.Events;

namespace CTUScheduler.Android.Configs;

public static class AndroidLoggingConfig
{
    private static bool _initialized;

    public static void Init()
    {
        if (_initialized)
            return;

        _initialized = true;

        var logPath = PathProvider.GetLogPath();

        const string logTemplate =
            "{Timestamp:HH:mm:ss} [{Level:u3}] {ShortTypeName,-40} | {Message}{NewLine}{Exception}";

        Log.Logger = new LoggerConfiguration()
#if DEBUG
            .MinimumLevel.Debug()
            .WriteTo.Debug(outputTemplate: logTemplate)
#else
            .MinimumLevel.Information()
#endif
            .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Extensions.Http", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithShortTypeName()
            .WriteTo.File(
                path: logPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate: logTemplate)
            .CreateLogger();

        LogHeader();
    }

    private static void LogHeader()
    {
        var headerLogger = Log.ForContext("ShortTypeName", "Host");
        var separator = new string('=', 60);

        headerLogger.Information(separator);
        headerLogger.Information("CTU-SCHEDULER ANDROID LOGGER (Started)");
        headerLogger.Information("Time: {Now:yyyy-MM-dd HH:mm:ss}", DateTime.Now);
        headerLogger.Information(separator);
    }

    public static void CloseAndFlush()
    {
        Log.ForContext("ShortTypeName", "Host")
            .Information("================= LOG END =================");
        Log.CloseAndFlush();
        _initialized = false;
    }
}
