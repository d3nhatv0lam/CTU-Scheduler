using System;
using System.Reactive;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.iOS;
using Avalonia.Markup.Xaml.Styling;
using CTUScheduler.AppServices.Extensions;
using CTUScheduler.Infrastructure.Extensions;
using CTUScheduler.iOS.Configs;
using CTUScheduler.iOS.Extensions;
using CTUScheduler.Mobile.UI.Extensions;
using CTUScheduler.Mobile.UI.Services.CrashReport;
using CTUScheduler.Mobile.UI.Templates;
using CTUScheduler.Presentation.Extensions;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using CTUScheduler.Presentation.Services.ApplicationStartup;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Shared.Behaviors;
using Foundation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia.Splat;
using Serilog;
using Splat.Microsoft.Extensions.DependencyInjection;
using UIKit;

namespace CTUScheduler.iOS;

[Register("AppDelegate")]
public partial class AppDelegate : AvaloniaAppDelegate<App>
{
    private static IServiceProvider? _serviceProvider;
    private static bool _globalHandlersAttached;

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        iOSLoggingConfig.Init();
        CrashReporter.EmergencyPresenter = new MobileCrashReportPresenter();
        AttachGlobalExceptionHandlers();
        AccessibilityPreferences.IsReduceMotionEnabled = UIAccessibility.IsReduceMotionEnabled;
        NSNotificationCenter.DefaultCenter.AddObserver(
            UIApplication.DidBecomeActiveNotification,
            _ => AccessibilityPreferences.IsReduceMotionEnabled = UIAccessibility.IsReduceMotionEnabled);

        return base.CustomizeAppBuilder(builder)
            .WithInterFont()
            .LogToTrace()
            .UseReactiveUIWithMicrosoftDependencyResolver(
                containerConfig: ConfigureServices,
                withResolver: sp =>
                {
                    _serviceProvider = sp;

                    CrashReporter.Current = sp?.GetService<ICrashReportService>();

                    var controller = sp?.GetRequiredService<IAppLifecycleController>();
                    controller?.NotifyStarted();
                },
                withReactiveUIBuilder: rxui =>
                {
                    rxui.WithExceptionHandler(Observer.Create<Exception>(ex =>
                    {
                        var rxLog = Log.ForContext("ShortTypeName", "UI");
                        rxLog.Error(ex, "ReactiveUI Pipeline/Command Exception");
                        CrashReporter.Show(ex, isFatal: false);
                    }));
                })
            .AfterSetup(afterSetupBuilder =>
            {
                if (afterSetupBuilder.Instance is not App app || _serviceProvider is not { } serviceProvider)
                    return;

                var mobileUiBaseUri = new Uri("avares://CTUScheduler.Mobile.UI/");
                app.Styles.Add(new StyleInclude(mobileUiBaseUri)
                {
                    Source = new Uri("avares://CTUScheduler.Mobile.UI/Styles/MobileCommon.axaml")
                });
                app.Styles.Add(new StyleInclude(mobileUiBaseUri)
                {
                    Source = new Uri("avares://CTUScheduler.Mobile.UI/Styles/Theme.iOS.axaml")
                });
                app.DataTemplates.Add(serviceProvider.GetRequiredService<MobileLayoutTemplate>());
                app.Startup = serviceProvider.GetRequiredService<IAppStartup>();
            });
    }

    [Export("applicationWillTerminate:")]
    public void WillTerminate(UIApplication application)
    {
        try
        {
            var controller = _serviceProvider?.GetService<IAppLifecycleController>();
            controller?.NotifyStopping();
            controller?.NotifyStopped();

            if (_serviceProvider is IAsyncDisposable asyncDisposable)
            {
                Task.Run(async () =>
                {
                    await asyncDisposable.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                }).GetAwaiter().GetResult();
            }
            else if (_serviceProvider is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        catch (Exception ex)
        {
            Log.ForContext("ShortTypeName", "Host")
                .Error(ex, "Error while cleaning up iOS services during termination.");
        }
        finally
        {
            iOSLoggingConfig.CloseAndFlush();
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(loggingBuilder => loggingBuilder.AddSerilog(dispose: false));

        services.UseMicrosoftDependencyResolver();

        services.AddInfrastructureServices();
        services.AddApplicationServices();
        services.AddSharedPresentationServices();
        services.AddMobileUiViews();
        services.AddiOSHeadServices();
    }

    private static void AttachGlobalExceptionHandlers()
    {
        if (_globalHandlersAttached)
            return;

        _globalHandlersAttached = true;

        AppDomain.CurrentDomain.UnhandledException += (_, appDomainArgs) =>
        {
            var ex = appDomainArgs.ExceptionObject as Exception;
            var logger = Log.ForContext("ShortTypeName", "Application");
            logger.Fatal(ex, "APP CRASH: Unhandled Exception on Non-UI Thread {IsTerminating}",
                appDomainArgs.IsTerminating);
            CrashReporter.Show(ex, isFatal: true);
        };

        TaskScheduler.UnobservedTaskException += (_, taskSchedulerArgs) =>
        {
            var logger = Log.ForContext("ShortTypeName", "Application");
            logger.Error(taskSchedulerArgs.Exception, "Background Task Error (Unobserved)");
            taskSchedulerArgs.SetObserved();
        };
    }
}
