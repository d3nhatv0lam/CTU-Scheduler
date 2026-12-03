using CTUScheduler.Android.Services;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Presentation.Services.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace CTUScheduler.Android.Extensions;

public static class AndroidServiceExtensions
{
    public static IServiceCollection AddAndroidHeadServices(
        this IServiceCollection services,
        IAndroidDocumentSaveLauncher documentSaveLauncher)
    {
        services.AddSingleton(documentSaveLauncher);
        services.AddSingleton<IExternalLauncherService, AndroidExternalLauncherService>();
        services.AddSingleton<IFileExportService, AndroidFileExportService>();
        services.AddSingleton<ICrashReportPresenter, AndroidCrashReportPresenter>();

        return services;
    }
}
