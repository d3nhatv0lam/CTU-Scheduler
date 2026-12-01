using System;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Authentication.Views;
using CTUScheduler.Presentation.Features.Contact.ViewModels;
using CTUScheduler.Presentation.Features.Contact.Views;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Features.CrashReport.Views;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels.Components;
using CTUScheduler.Presentation.Features.Grades.Views;
using CTUScheduler.Presentation.Features.Grades.Views.Components;
using CTUScheduler.Presentation.Features.Home.ViewModels;
using CTUScheduler.Presentation.Features.Home.Views;
using CTUScheduler.Presentation.Features.Pagination.Interfaces;
using CTUScheduler.Presentation.Features.Pagination.Views;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Features.Scheduling.Views.Components;
using CTUScheduler.Presentation.Features.Scheduling.Views.Shells;
using CTUScheduler.Presentation.Features.Scheduling.Views.Steps;
using CTUScheduler.Presentation.Features.Setting.ViewModels;
using CTUScheduler.Presentation.Features.Setting.Views;
using CTUScheduler.Presentation.Features.SplashScreen.ViewModels;
using CTUScheduler.Presentation.Features.SplashScreen.Views;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using CTUScheduler.Presentation.Features.TimetableManager.Views;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Features.TimetableRefactor.Views;
using CTUScheduler.Presentation.Features.Updater.ViewModels;
using CTUScheduler.Presentation.Features.Updater.Views;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Shared.Controls.Timeline;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Dialogs.Views;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using CTUScheduler.Presentation.Shells.AppShell.Views;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using CTUScheduler.Presentation.Shells.MainShell.Views;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;

namespace CTUScheduler.Presentation.Extensions;

public static class DesktopServiceExtensions
{
    /// <summary>
    /// Đăng ký Shared Presentation Services cùng các Desktop Views/Windows tương thích trong giai đoạn chuyển tiếp Phase 1A.
    /// </summary>
    public static IServiceCollection AddPresentationServices(this IServiceCollection services)
    {
        services.AddSharedPresentationServices();

        // --- Phase 1A Desktop Platform & Presenter Compatibility ---
        services.AddSingleton<IFileExportService, DesktopFileExportService>();
        services.AddSingleton<ICrashReportPresenter, DesktopCrashReportPresenter>();
        services.AddSingleton<IRootViewFactory, SingleViewRootFactory>();

        // --- Desktop Windows & Typed Startup Factories ---
        services.AddTransient<SplashScreenWindow>();
        services.AddTransient<MainWindow>();
        services.AddTransient<CrashReportWindow>();
        services.AddSingleton<Func<SplashScreenViewModel>>(sp => () => sp.GetRequiredService<SplashScreenViewModel>());
        services.AddSingleton<Func<SplashScreenWindow>>(sp => () => sp.GetRequiredService<SplashScreenWindow>());
        services.AddSingleton<Func<MainWindow>>(sp => () => sp.GetRequiredService<MainWindow>());

        // --- Explicit ReactiveUI Views (No Scrutor scanning) ---
        services.AddTransient<IViewFor<LoginViewModel>, LoginView>();
        services.AddTransient<IViewFor<ContactViewModel>, ContactView>();
        services.AddTransient<IViewFor<CrashReportViewModel>, CrashReportWindow>();
        services.AddTransient<IViewFor<GradeChartsViewModel>, GradeChartsView>();
        services.AddTransient<IViewFor<GradeTranscriptListViewModel>, GradeTranscriptListView>();
        services.AddTransient<IViewFor<GradesViewModel>, GradesView>();
        services.AddTransient<IViewFor<HomeViewModel>, HomeView>();
        services.AddTransient<IViewFor<IPaginationInteraction>, PaginationView>();
        services.AddTransient<IViewFor<AvoidanceFilterViewModel>, AvoidanceFilterView>();
        services.AddTransient<IViewFor<SchedulingDialogViewModel>, SchedulingDialogView>();
        services.AddTransient<IViewFor<SchedulingWizardViewModel>, SchedulingWizardView>();
        services.AddTransient<IViewFor<FindCourseViewModel>, FindCourseView>();
        services.AddTransient<IViewFor<SelectionViewModel>, SelectionView>();
        services.AddTransient<IViewFor<TimetableSchedulerViewModel>, TimetableSchedulerView>();
        services.AddTransient<IViewFor<SettingViewModel>, SettingView>();
        services.AddTransient<IViewFor<SplashScreenViewModel>, SplashScreenWindow>();
        services.AddTransient<IViewFor<TimetableManagerViewModel>, TimetableManagerView>();
        services.AddTransient<IViewFor<TimetableLayoutBaseViewModel>, TimetableLayoutView>();
        services.AddTransient<IViewFor<TimetableViewModel>, TimetableView>();
        services.AddTransient<IViewFor<UpdateViewModel>, UpdateView>();
        services.AddTransient<IViewFor<TimelineViewModel>, TimelineControl>();
        services.AddTransient<IViewFor<ConfirmDialogViewModel>, ConfirmDialogView>();
        services.AddTransient<IViewFor<MainShellViewModel>, MainShellView>();
        services.AddTransient<IViewFor<MainViewModel>, MainView>();

        return services;
    }
}