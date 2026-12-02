using CTUScheduler.Mobile.UI.Factories;
using CTUScheduler.Mobile.UI.Templates;
using CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Factories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ReactiveUI;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableManager;

public static class TimetableViewsRegistration
{
    public static IServiceCollection AddTimetableMobileViews(this IServiceCollection services)
    {
        services.AddTransient<IViewFor<TimetableManagerViewModel>, TimetableManagerView>();
        services.AddTransient<IViewFor<TimetableLayoutBaseViewModel>, TimetableLayoutView>();
        services.AddTransient<IViewFor<TimetableViewModel>, TimetableView>();
        services.AddSingleton<ITimetableViewFactory, MobileTimetableViewFactory>();
        services.TryAddSingleton<MobileLayoutTemplate>();

        return services;
    }
}
