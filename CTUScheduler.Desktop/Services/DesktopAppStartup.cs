using System;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using CTUScheduler.Desktop.Views;
using CTUScheduler.Presentation.Features.SplashScreen.ViewModels;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using CTUScheduler.Presentation.Services.ApplicationStartup;
using CTUScheduler.Presentation.Shared.Interfaces;

namespace CTUScheduler.Desktop.Services;

public sealed class DesktopAppStartup : IAppStartup
{
    private readonly Func<SplashScreenViewModel> _splashScreenViewModelFactory;
    private readonly Func<SplashScreenWindow> _splashScreenWindowFactory;
    private readonly Func<MainWindow> _mainWindowFactory;
    private readonly IUiShutdownCoordinator _shutdown;
    private readonly IAppLifecycleController _controller;

    public DesktopAppStartup(
        Func<SplashScreenViewModel> splashScreenViewModelFactory,
        Func<SplashScreenWindow> splashScreenWindowFactory,
        Func<MainWindow> mainWindowFactory,
        IUiShutdownCoordinator shutdown,
        IAppLifecycleController controller)
    {
        _splashScreenViewModelFactory = splashScreenViewModelFactory;
        _splashScreenWindowFactory = splashScreenWindowFactory;
        _mainWindowFactory = mainWindowFactory;
        _shutdown = shutdown;
        _controller = controller;
    }

    public void Initialize(IApplicationLifetime lifetime)
    {
        if (lifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return;

        LinkDesktopLifetime(desktop);

        var splashScreenViewModel = _splashScreenViewModelFactory();
        var splashScreen = _splashScreenWindowFactory();
        splashScreen.DataContext = splashScreenViewModel;

        if (splashScreenViewModel is IRequestClose requestClose)
        {
            Action<object?>? handler = null;
            handler = _ =>
            {
                requestClose.RequestClose -= handler;

                var mainWindow = _mainWindowFactory();

                desktop.MainWindow = mainWindow;
                desktop.MainWindow.Show();

                splashScreen.Close();
            };
            requestClose.RequestClose += handler;
        }

        desktop.MainWindow = splashScreen;
    }

    private void LinkDesktopLifetime(IClassicDesktopStyleApplicationLifetime desktop)
    {
        _controller.ShutdownRequested += () =>
        {
            Dispatcher.UIThread.Post(() => desktop.Shutdown());
        };

        desktop.Exit += (_, _) =>
        {
            _controller.NotifyStopping();
            _shutdown.DisposeUiServices();
            _controller.NotifyStopped();
        };
    }
}
