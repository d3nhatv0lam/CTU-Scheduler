using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Contact.ViewModels;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels.Components;
using CTUScheduler.Presentation.Features.Home.ViewModels;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Features.Setting.ViewModels;
using CTUScheduler.Presentation.Features.SplashScreen.ViewModels;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Features.Updater.ViewModels;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using CTUScheduler.Presentation.Services.ApplicationStartup;
using CTUScheduler.Presentation.Services.ControlRenderer;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Services.UserInteractionService;
using CTUScheduler.Presentation.Services.UserInteractionService.Implementations.Ursa.Dialogs;
using CTUScheduler.Presentation.Services.UserInteractionService.Implementations.Ursa.Notifications;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.ViewContext;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using CTUScheduler.Presentation.Services.Viewport;
using CTUScheduler.Presentation.Shared.Controls.Timeline;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using CTUScheduler.Presentation.Shells.MainShell.Models;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;

namespace CTUScheduler.Presentation.Extensions;

public static class SharedPresentationServiceExtensions
{
    /// <summary>
    /// Đăng ký tường minh các ViewModel và Presentation Service dùng chung đa nền tảng (không dùng reflection scanning).
    /// </summary>
    public static IServiceCollection AddSharedPresentationServices(this IServiceCollection services)
    {
        // --- Singleton ViewModels ---
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<IUiDisposable>(sp => sp.GetRequiredService<MainViewModel>());

        // --- Transient ViewModels ---
        services.AddTransient<MainShellViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<TimetableManagerViewModel>();
        services.AddTransient<TimetableEditorViewModel>();
        services.AddTransient<TimetablePreviewViewModel>();
        services.AddTransient<TimetableViewModel>();
        services.AddTransient<SchedulingDialogViewModel>();
        services.AddTransient<SchedulingWizardViewModel>();
        services.AddTransient<SelectionViewModel>();
        services.AddTransient<FindCourseViewModel>();
        services.AddTransient<TimetableSchedulerViewModel>();
        services.AddTransient<SchedulingCourseCoordinatorViewModel>();
        services.AddTransient<SchedulingCourseViewModel>();
        services.AddTransient<GradesViewModel>();
        services.AddTransient<GradeChartsViewModel>();
        services.AddTransient<GradeTranscriptListViewModel>();
        services.AddTransient<SemesterGradeGroupViewModel>();
        services.AddTransient<ContactViewModel>();
        services.AddTransient<SettingViewModel>();
        services.AddTransient<SplashScreenViewModel>();
        services.AddTransient<UpdateViewModel>();
        services.AddTransient<ConfirmDialogViewModel>();
        services.AddTransient<TimelineViewModel>();
        services.AddTransient<CrashReportViewModel>();

        // --- Navigation & Factories ---
        services.AddSingleton<IViewModelFactory, ViewModelFactory>();
        services.AddSingleton<INavigationRegionManager, NavigationRegionManager>();
        services.AddSingleton<IBackNavigationCoordinator, BackNavigationCoordinator>();
        services.AddSingleton(_ => MainShellNavigationOptions.CreateDesktopDefault());
        services.AddSingleton<IRootViewFactory, SingleViewRootFactory>();
        services.AddSingleton<ITimetableViewFactory, ViewLocatorTimetableViewFactory>();
        services.AddTransient<IViewFor<TimelineViewModel>, TimelineControl>();

        // --- UI Helper & Platform Services ---
        services.AddSingleton<IViewContextService, ViewContextService>()
            .AddSingleton<IViewportService, ViewportService>()
            .AddSingleton<UrsaToast>()
            .AddSingleton<IToastService>(sp => sp.GetRequiredService<UrsaToast>())
            .AddSingleton<IUiDisposable>(sp => sp.GetRequiredService<UrsaToast>())
            .AddSingleton<UrsaNotification>()
            .AddSingleton<INotificationService>(sp => sp.GetRequiredService<UrsaNotification>())
            .AddSingleton<IUiDisposable>(sp => sp.GetRequiredService<UrsaNotification>())
            .AddSingleton<IDialogService, UrsaDialogService>()
            .AddSingleton<IUserInteractionService, UserInteractionService>()
            .AddSingleton<IControlRendererService, ControlRendererService>()
            .AddSingleton<ITimetablePreviewRenderer, TimetablePreviewRenderer>()
            .AddSingleton<IExternalLauncherService, AvaloniaExternalLauncherService>()
            .AddSingleton<IFilePickerService, AvaloniaFilePickerService>();

        // --- Scheduling Strategies ---
        services.AddTransient<PlannedCourseLoader>();
        services.AddTransient<ManualSchedulingStrategy>();
        services.AddTransient<QuickSchedulingStrategy>();
        services.AddTransient<KeepRegisteredSchedulingStrategy>();

        // --- Lifecycle, Startup, Theme, CrashReport ---
        services.AddSingleton<AppLifecycleManager>()
            .AddSingleton<IAppLifecycleController>(sp => sp.GetRequiredService<AppLifecycleManager>())
            .AddSingleton<IAppLifecycleService>(sp => sp.GetRequiredService<AppLifecycleManager>());
        services.AddSingleton<IUiShutdownCoordinator, UiShutdownCoordinator>();
        services.AddSingleton<IAppStartup, AppStartup>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<ICrashReportService, CrashReportService>();

        return services;
    }
}
