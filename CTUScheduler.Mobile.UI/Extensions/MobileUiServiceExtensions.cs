using CTUScheduler.Mobile.UI.Factories;
using CTUScheduler.Mobile.UI.Services.CrashReport;
using CTUScheduler.Mobile.UI.Services.Dialogs;
using CTUScheduler.Mobile.UI.Services.Notifications;
using CTUScheduler.Mobile.UI.Templates;
using CTUScheduler.Mobile.UI.Views.Features.Authentication;
using CTUScheduler.Mobile.UI.Views.Features.Scheduling;
using CTUScheduler.Mobile.UI.Views.Features.TimetableManager;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shells.MainShell.Models;
using Microsoft.Extensions.DependencyInjection;

namespace CTUScheduler.Mobile.UI.Extensions;

public static class MobileUiServiceExtensions
{
    public static IServiceCollection AddMobileUiViews(this IServiceCollection services)
    {
        services.AddSingleton<MobileLayoutTemplate>();
        services.AddSingleton<IRootViewFactory, MobileRootViewFactory>();
        services.AddSingleton<ICrashReportPresenter, MobileCrashReportPresenter>();
        services.AddSingleton(_ => MainShellNavigationOptions.CreateMobileDefault());

        services.AddSingleton<MobileToastService>();
        services.AddSingleton<IToastService>(sp => sp.GetRequiredService<MobileToastService>());
        services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<MobileToastService>());
        services.AddSingleton<IUiDisposable>(sp => sp.GetRequiredService<MobileToastService>());
        services.AddSingleton<MobileDialogService>();
        services.AddSingleton<IDialogService>(sp => sp.GetRequiredService<MobileDialogService>());
        services.AddSingleton<IMobileModalStackHost>(sp => sp.GetRequiredService<MobileDialogService>());

        services.AddMobileShellViews();
        services.AddAuthHomeMobileViews();
        services.AddSchedulingMobileViews();
        services.AddTimetableMobileViews();
        services.AddGradesContactMobileViews();

        return services;
    }
}
