using CTUScheduler.Mobile.UI.Views.Features.Contact;
using CTUScheduler.Mobile.UI.Views.Features.Grades;
using CTUScheduler.Mobile.UI.Views.Features.Grades.Components;
using CTUScheduler.Mobile.UI.Views.Features.Setting;
using CTUScheduler.Presentation.Features.Contact.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels.Components;
using CTUScheduler.Presentation.Features.Setting.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;

namespace CTUScheduler.Mobile.UI.Extensions;

public static class GradesContactViewsRegistration
{
    public static IServiceCollection AddGradesContactMobileViews(this IServiceCollection services)
    {
        services.AddTransient<IViewFor<GradesViewModel>, GradesView>();
        services.AddTransient<IViewFor<GradeTranscriptListViewModel>, GradeTranscriptListView>();
        services.AddTransient<IViewFor<GradeChartsViewModel>, GradeChartsView>();
        services.AddTransient<IViewFor<ContactViewModel>, ContactView>();
        services.AddTransient<IViewFor<SettingViewModel>, SettingView>();

        return services;
    }
}
