using CTUScheduler.Mobile.UI.Views.Features.Home;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Home.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;

namespace CTUScheduler.Mobile.UI.Views.Features.Authentication;

public static class AuthHomeViewsRegistration
{
    public static IServiceCollection AddAuthHomeMobileViews(this IServiceCollection services)
    {
        services.AddTransient<IViewFor<LoginViewModel>, LoginView>();
        services.AddTransient<IViewFor<HomeViewModel>, HomeView>();

        return services;
    }
}
