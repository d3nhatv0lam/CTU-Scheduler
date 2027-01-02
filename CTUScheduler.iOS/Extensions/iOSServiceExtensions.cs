using CTUScheduler.iOS.Services;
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
        services.AddSingleton<ISecureStorage, iOSSecureStorage>();

        return services;
    }
}
