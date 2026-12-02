using System;
using Avalonia.Controls;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSettingService;
using CTUScheduler.Mobile.UI.Views.Shells.AppShell;
using CTUScheduler.Presentation.Services.Factories;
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

    public MobileRootViewFactory(
        MainViewModel mainViewModel,
        IAppBootstrapService bootstrapService,
        IViewLocator viewLocator,
        IUserSettingService userSettingService,
        IThemeService themeService)
    {
        _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));
        _bootstrapService = bootstrapService ?? throw new ArgumentNullException(nameof(bootstrapService));
        _viewLocator = viewLocator ?? throw new ArgumentNullException(nameof(viewLocator));
        _userSettingService = userSettingService ?? throw new ArgumentNullException(nameof(userSettingService));
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));
    }

    public Control CreateRootView()
    {
        Control mainView = _viewLocator.ResolveView(_mainViewModel) as Control ?? new MainView();
        mainView.DataContext = _mainViewModel;
        return new SingleView(_mainViewModel, _bootstrapService, mainView, _userSettingService, _themeService);
    }
}
