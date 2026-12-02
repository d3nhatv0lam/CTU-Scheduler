using CTUScheduler.Mobile.UI.Factories;
using CTUScheduler.Mobile.UI.Templates;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Shells.MainShell.Models;
using Microsoft.Extensions.DependencyInjection;

namespace CTUScheduler.Mobile.UI.Extensions;

public static class MobileUiServiceExtensions
{
    public static IServiceCollection AddMobileUiViews(this IServiceCollection services)
    {
        services.AddSingleton<MobileLayoutTemplate>();
        services.AddSingleton<IRootViewFactory, MobileRootViewFactory>();
        services.AddSingleton(_ => MainShellNavigationOptions.CreateMobileDefault());
        services.AddMobileShellViews();

        return services;
    }
}
