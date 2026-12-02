using System;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Core.Models.Settings;
using CTUScheduler.Desktop.Services;
using CTUScheduler.Desktop.Views;
using CTUScheduler.Presentation.Features.SplashScreen.ViewModels;
using CTUScheduler.Presentation.Features.Updater.ViewModels;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using CTUScheduler.Presentation.Services.ApplicationStartup;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Services.Platform;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using Velopack;
using Velopack.Sources;

namespace CTUScheduler.Desktop.Extensions;

public static class DesktopServiceExtensions
{
    public static IServiceCollection AddDesktopHeadServices(this IServiceCollection services)
    {
        // --- Desktop OS Platform & Lifecycle Adapters ---
        services.AddSingleton<DesktopAppLifecycleManager>()
            .AddSingleton<AppLifecycleManager>(sp => sp.GetRequiredService<DesktopAppLifecycleManager>())
            .AddSingleton<IAppLifecycleController>(sp => sp.GetRequiredService<DesktopAppLifecycleManager>())
            .AddSingleton<IAppLifecycleService>(sp => sp.GetRequiredService<DesktopAppLifecycleManager>());
        services.AddSingleton<IExternalLauncherService, DesktopExternalLauncherService>();
        services.AddSingleton<IFileExportService, DesktopFileExportService>();
        services.AddSingleton<ICrashReportPresenter, DesktopCrashReportPresenter>();
        services.AddSingleton<IAppStartup, DesktopAppStartup>();

        // --- Velopack Update Service (overrides AssemblyVersionUpdateService) ---
        services.AddSingleton<UpdateManager>(_ =>
            new UpdateManager(new GithubSource(AppConstants.Urls.GithubRepo, string.Empty, false)));
        services.AddSingleton<IUpdateService, VelopackUpdateService>();

        // --- Desktop Windows, Head Views & Typed Startup Factories ---
        services.AddTransient<SplashScreenWindow>();
        services.AddTransient<MainWindow>();
        services.AddTransient<CrashReportWindow>();
        services.AddSingleton<Func<SplashScreenViewModel>>(sp => () => sp.GetRequiredService<SplashScreenViewModel>());
        services.AddSingleton<Func<SplashScreenWindow>>(sp => () => sp.GetRequiredService<SplashScreenWindow>());
        services.AddSingleton<Func<MainWindow>>(sp => () => sp.GetRequiredService<MainWindow>());

        services.AddTransient<IViewFor<SplashScreenViewModel>, SplashScreenWindow>();
        services.AddTransient<IViewFor<UpdateViewModel>, UpdateView>();

        return services;
    }
}
