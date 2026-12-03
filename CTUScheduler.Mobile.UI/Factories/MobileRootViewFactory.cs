using System;
using Avalonia.Controls;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSettingService;
using CTUScheduler.Mobile.UI.Views.Shells.AppShell;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using ReactiveUI;

namespace CTUScheduler.Mobile.UI.Factories;

public sealed class MobileRootViewFactory : IRootViewFactory
{
    private readonly MainViewModel _mainViewModel;
    private readonly IAppBootstrapService _bootstrapService;
    private readonly IViewLocator _viewLocator;
    private readonly IUserSettingService _userSettingService;
    private readonly IThemeService _themeService;
    private readonly IBackNavigationCoordinator _backNavigationCoordinator;

    public MobileRootViewFactory(
        MainViewModel mainViewModel,
        IAppBootstrapService bootstrapService,
        IViewLocator viewLocator,
        IUserSettingService userSettingService,
        IThemeService themeService,
        IBackNavigationCoordinator backNavigationCoordinator)
    {
        ArgumentNullException.ThrowIfNull(mainViewModel);
        ArgumentNullException.ThrowIfNull(bootstrapService);
        ArgumentNullException.ThrowIfNull(viewLocator);
        ArgumentNullException.ThrowIfNull(userSettingService);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);

        _mainViewModel = mainViewModel;
        _bootstrapService = bootstrapService;
        _viewLocator = viewLocator;
        _userSettingService = userSettingService;
        _themeService = themeService;
        _backNavigationCoordinator = backNavigationCoordinator;
    }

    public Control CreateRootView()
    {
        Control mainView = _viewLocator.ResolveView(_mainViewModel) as Control ?? new MainView();
        mainView.DataContext = _mainViewModel;
        return new SingleView(
            _mainViewModel,
            _bootstrapService,
            mainView,
            _userSettingService,
            _themeService,
            _backNavigationCoordinator);
    }
}
