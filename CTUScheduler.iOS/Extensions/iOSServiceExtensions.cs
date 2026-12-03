using CTUScheduler.iOS.Services;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Presentation.Services.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace CTUScheduler.iOS.Extensions;

public static class iOSServiceExtensions
{
    public static IServiceCollection AddiOSHeadServices(this IServiceCollection services)
    {
        services.AddSingleton<IExternalLauncherService, iOSExternalLauncherService>();
        services.AddSingleton<IFileExportService, iOSFileExportService>();
        services.AddSingleton<ICrashReportPresenter, iOSCrashReportPresenter>();

        return services;
    }
}
