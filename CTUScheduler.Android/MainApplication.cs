using System;
using System.Reactive;
using System.Threading.Tasks;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.Styling;
using CTUScheduler.Android.Configs;
using CTUScheduler.Android.Extensions;
using CTUScheduler.Android.Services;
using CTUScheduler.AppServices.Extensions;
using CTUScheduler.Infrastructure.Extensions;
using CTUScheduler.Mobile.UI.Extensions;
using CTUScheduler.Mobile.UI.Templates;
using CTUScheduler.Presentation.Extensions;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using CTUScheduler.Presentation.Services.ApplicationStartup;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia.Splat;
using Serilog;
using Splat.Microsoft.Extensions.DependencyInjection;

namespace CTUScheduler.Android;

[global::Android.App.Application]
public sealed class MainApplication : AvaloniaAndroidApplication<App>
{
    private IServiceProvider? _serviceProvider;
    private readonly AndroidDocumentSaveLauncher _documentSaveLauncher = new();
    private static bool _globalHandlersAttached;

    internal AndroidDocumentSaveLauncher DocumentSaveLauncher => _documentSaveLauncher;

    public MainApplication(IntPtr javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    public override void OnCreate()
    {
        AndroidLoggingConfig.Init();
        CrashReporter.EmergencyPresenter = new AndroidCrashReportPresenter();
        AttachGlobalExceptionHandlers();

        base.OnCreate();
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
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
            .AfterSetup(appBuilder =>
            {
                if (appBuilder.Instance is not App app || _serviceProvider is not { } serviceProvider)
                    return;

                var mobileCommonUri = new Uri("avares://CTUScheduler.Mobile.UI/Styles/MobileCommon.axaml");
                var androidThemeUri = new Uri("avares://CTUScheduler.Mobile.UI/Styles/Theme.Android.axaml");
                app.Styles.Add(new StyleInclude(mobileCommonUri) { Source = mobileCommonUri });
                app.Styles.Add(new StyleInclude(androidThemeUri) { Source = androidThemeUri });

                app.DataTemplates.Add(serviceProvider.GetRequiredService<MobileLayoutTemplate>());

                var innerStartup = serviceProvider.GetRequiredService<IAppStartup>();
                var backCoordinator = serviceProvider.GetRequiredService<IBackNavigationCoordinator>();

                if (app.ApplicationLifetime is ISingleViewApplicationLifetime { MainView: not null } singleView)
                {
                    app.Startup = innerStartup;
                    HookSingleViewBackNavigation(singleView, backCoordinator);
                }
                else
                {
                    app.Startup = new BackNavigationAppStartup(innerStartup, backCoordinator);
                }
            });
    }

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(loggingBuilder => loggingBuilder.AddSerilog(dispose: false));

        services.UseMicrosoftDependencyResolver();

        services.AddInfrastructureServices();
        services.AddApplicationServices();
        services.AddSharedPresentationServices();
        services.AddMobileUiViews();
        services.AddAndroidHeadServices(_documentSaveLauncher);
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

        AndroidEnvironment.UnhandledExceptionRaiser += (_, args) =>
        {
            var logger = Log.ForContext("ShortTypeName", "Application");
            logger.Fatal(args.Exception, "APP CRASH: Unhandled Android Runtime Exception");
            CrashReporter.Show(args.Exception, isFatal: true);
        };
    }

    private static void HookSingleViewBackNavigation(
        ISingleViewApplicationLifetime singleView,
        IBackNavigationCoordinator backCoordinator)
    {
        var mainView = singleView.MainView;
        if (mainView is null)
            return;

        TopLevel? hookedTopLevel = null;

        void OnBackRequested(object? sender, RoutedEventArgs e)
        {
            if (backCoordinator.HandleBackRequest())
            {
                e.Handled = true;
            }
        }

        void AttachTopLevel()
        {
            var topLevel = TopLevel.GetTopLevel(mainView);
            if (topLevel is null || ReferenceEquals(hookedTopLevel, topLevel))
                return;

            DetachTopLevel();
            hookedTopLevel = topLevel;
            hookedTopLevel.BackRequested += OnBackRequested;
        }

        void DetachTopLevel()
        {
            if (hookedTopLevel is null)
                return;

            hookedTopLevel.BackRequested -= OnBackRequested;
            hookedTopLevel = null;
        }

        mainView.AttachedToVisualTree += (_, _) => AttachTopLevel();
        mainView.DetachedFromVisualTree += (_, _) => DetachTopLevel();

        AttachTopLevel();
    }

    private sealed class BackNavigationAppStartup : IAppStartup
    {
        private readonly IAppStartup _inner;
        private readonly IBackNavigationCoordinator _backCoordinator;

        public BackNavigationAppStartup(
            IAppStartup inner,
            IBackNavigationCoordinator backCoordinator)
        {
            _inner = inner;
            _backCoordinator = backCoordinator;
        }

        public void Initialize(IApplicationLifetime lifetime)
        {
            _inner.Initialize(lifetime);

            if (lifetime is ISingleViewApplicationLifetime singleView)
            {
                HookSingleViewBackNavigation(singleView, _backCoordinator);
            }
        }
    }
}
