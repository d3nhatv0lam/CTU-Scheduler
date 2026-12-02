using CTUScheduler.Mobile.UI.Views.Features.CrashReport;
using CTUScheduler.Mobile.UI.Views.Features.Pagination;
using CTUScheduler.Mobile.UI.Views.Shared.Dialogs;
using CTUScheduler.Mobile.UI.Views.Shells.AppShell;
using CTUScheduler.Mobile.UI.Views.Shells.MainShell;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Features.Pagination.Interfaces;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;

namespace CTUScheduler.Mobile.UI.Extensions;

public static class MobileShellUiExtensions
{
    public static IServiceCollection AddMobileShellViews(this IServiceCollection services)
    {
        services.AddTransient<IViewFor<MainViewModel>, MainView>();
        services.AddTransient<IViewFor<MainShellViewModel>, MainShellView>();
        services.AddTransient<IViewFor<ConfirmDialogViewModel>, ConfirmDialogView>();
        services.AddTransient<IViewFor<CrashReportViewModel>, CrashReportView>();
        services.AddTransient<IViewFor<IPaginationInteraction>, PaginationView>();

        return services;
    }
}
