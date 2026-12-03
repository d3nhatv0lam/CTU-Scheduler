using CTUScheduler.Desktop.UI.Factories;
using CTUScheduler.Desktop.UI.Templates;
using CTUScheduler.Desktop.UI.Views.Features.Authentication;
using CTUScheduler.Desktop.UI.Views.Features.Contact;
using CTUScheduler.Desktop.UI.Views.Features.CrashReport;
using CTUScheduler.Desktop.UI.Views.Features.Grades;
using CTUScheduler.Desktop.UI.Views.Features.Grades.Components;
using CTUScheduler.Desktop.UI.Views.Features.Home;
using CTUScheduler.Desktop.UI.Views.Features.Pagination;
using CTUScheduler.Desktop.UI.Views.Features.Scheduling.Components;
using CTUScheduler.Desktop.UI.Views.Features.Scheduling.Shells;
using CTUScheduler.Desktop.UI.Views.Features.Scheduling.Steps;
using CTUScheduler.Desktop.UI.Views.Features.Setting;
using CTUScheduler.Desktop.UI.Views.Features.TimetableManager;
using CTUScheduler.Desktop.UI.Views.Features.TimetableRefactor;
using CTUScheduler.Desktop.UI.Views.Shared.Dialogs;
using CTUScheduler.Desktop.UI.Views.Shells.AppShell;
using CTUScheduler.Desktop.UI.Views.Shells.MainShell;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Contact.ViewModels;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels.Components;
using CTUScheduler.Presentation.Features.Home.ViewModels;
using CTUScheduler.Presentation.Features.Pagination.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Features.Setting.ViewModels;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;

namespace CTUScheduler.Desktop.UI.Extensions;

public static class DesktopUiServiceExtensions
{
    public static IServiceCollection AddDesktopUiViews(this IServiceCollection services)
    {
        services.AddSingleton<DesktopLayoutTemplate>();
        services.AddSingleton<ITimetableViewFactory, DesktopTimetableViewFactory>();

        services.AddTransient<IViewFor<MainViewModel>, MainView>();
        services.AddTransient<IViewFor<MainShellViewModel>, MainShellView>();
        services.AddTransient<IViewFor<LoginViewModel>, LoginView>();
        services.AddTransient<IViewFor<HomeViewModel>, HomeView>();
        services.AddTransient<IViewFor<TimetableManagerViewModel>, TimetableManagerView>();
        services.AddTransient<IViewFor<TimetableLayoutBaseViewModel>, TimetableLayoutView>();
        services.AddTransient<IViewFor<TimetableViewModel>, TimetableView>();
        services.AddTransient<IViewFor<SchedulingDialogViewModel>, SchedulingDialogView>();
        services.AddTransient<IViewFor<SchedulingWizardViewModel>, SchedulingWizardView>();
        services.AddTransient<IViewFor<SelectionViewModel>, SelectionView>();
        services.AddTransient<IViewFor<FindCourseViewModel>, FindCourseView>();
        services.AddTransient<IViewFor<AvoidanceFilterViewModel>, AvoidanceFilterView>();
        services.AddTransient<IViewFor<TimetableSchedulerViewModel>, TimetableSchedulerView>();
        services.AddTransient<IViewFor<GradesViewModel>, GradesView>();
        services.AddTransient<IViewFor<GradeTranscriptListViewModel>, GradeTranscriptListView>();
        services.AddTransient<IViewFor<GradeChartsViewModel>, GradeChartsView>();
        services.AddTransient<IViewFor<ContactViewModel>, ContactView>();
        services.AddTransient<IViewFor<SettingViewModel>, SettingView>();
        services.AddTransient<IViewFor<ConfirmDialogViewModel>, ConfirmDialogView>();
        services.AddTransient<IViewFor<IPaginationInteraction>, PaginationView>();
        services.AddTransient<IViewFor<CrashReportViewModel>, CrashReportView>();

        return services;
    }
}
