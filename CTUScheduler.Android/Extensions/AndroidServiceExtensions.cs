using CTUScheduler.Android.Services;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Infrastructure.Services.Network;
using CTUScheduler.Presentation.Services.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xamarin.Android.Net;

namespace CTUScheduler.Android.Extensions;

public static class AndroidServiceExtensions
{
    public static IServiceCollection AddAndroidHeadServices(this IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton<ICtuHttpHandlerFactory, AndroidCtuHttpHandlerFactory>());
        services.ConfigureHttpClientDefaults(builder =>
            builder.ConfigurePrimaryHttpMessageHandler(() => new AndroidMessageHandler()));
        services.AddSingleton<IExternalLauncherService, AndroidExternalLauncherService>();
        services.AddSingleton<IFileExportService, AndroidFileExportService>();
        services.AddSingleton<ISecureStorage, AndroidSecureStorage>();

        return services;
    }
}
