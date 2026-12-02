using CTUScheduler.Mobile.UI.Views.Features.Scheduling.Components;
using CTUScheduler.Mobile.UI.Views.Features.Scheduling.Shells;
using CTUScheduler.Mobile.UI.Views.Features.Scheduling.Steps;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling;

public static class SchedulingViewsRegistration
{
    public static IServiceCollection AddSchedulingMobileViews(this IServiceCollection services)
    {
        services.AddTransient<IViewFor<SchedulingDialogViewModel>, SchedulingDialogView>();
        services.AddTransient<IViewFor<SchedulingWizardViewModel>, SchedulingWizardView>();
        services.AddTransient<IViewFor<SelectionViewModel>, SelectionView>();
        services.AddTransient<IViewFor<FindCourseViewModel>, FindCourseView>();
        services.AddTransient<IViewFor<AvoidanceFilterViewModel>, AvoidanceFilterView>();
        services.AddTransient<IViewFor<TimetableSchedulerViewModel>, TimetableSchedulerView>();

        return services;
    }
}
