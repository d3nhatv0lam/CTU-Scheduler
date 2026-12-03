using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Interactivity;
using CTUScheduler.Mobile.UI.Helpers;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using Material.Icons;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Shells.MainShell;

public partial class MainShellView : ReactiveUserControl<MainShellViewModel>
{
    private readonly IBackNavigationCoordinator? _backNavigationCoordinator;
    private readonly IThemeService? _themeService;
    private bool _isLogoutInFlight;

    public MainShellView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            ThemeSegmentedPickerHelper
                .Bind(ThemeSegmentedBar, _themeService)
                .DisposeWith(disposables);

            UpdateThemeToggleIcon();
            if (Application.Current is { } app)
            {
                Observable.FromEvent<EventHandler, EventArgs>(
                        h => (_, e) => h(e),
                        h => app.ActualThemeVariantChanged += h,
                        h => app.ActualThemeVariantChanged -= h)
                    .ObserveOn(RxSchedulers.MainThreadScheduler)
                    .Subscribe(_ => UpdateThemeToggleIcon())
                    .DisposeWith(disposables);
            }

            if (_backNavigationCoordinator is not null)
            {
                _backNavigationCoordinator
                    .RegisterHandler(150, HandleInnerRouterBack)
                    .DisposeWith(disposables);
            }
        });
    }

    [ActivatorUtilitiesConstructor]
    public MainShellView(
        IBackNavigationCoordinator backNavigationCoordinator,
        IThemeService themeService) : this()
    {
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);
        ArgumentNullException.ThrowIfNull(themeService);

        _backNavigationCoordinator = backNavigationCoordinator;
        _themeService = themeService;
        AccountSheet.BackNavigationCoordinator = backNavigationCoordinator;
    }

    private void OnOpenAccountSheetClick(object? sender, RoutedEventArgs e)
    {
        ThemeSegmentedPickerHelper.SyncFromApp(ThemeSegmentedBar, _themeService);
        AccountSheet.Open();
    }

    private void OnQuickToggleThemeClick(object? sender, RoutedEventArgs e)
    {
        ThemeSegmentedPickerHelper.CycleLightDark(_themeService);
        UpdateThemeToggleIcon();
    }

    private async void OnAccountLogoutClick(object? sender, RoutedEventArgs e)
    {
        if (_isLogoutInFlight || ViewModel is not { } vm)
            return;

        _isLogoutInFlight = true;
        try
        {
            await AccountSheet.CloseAsync();

            if (((ICommand)vm.LogoutCommand).CanExecute(null))
            {
                await vm.LogoutCommand.Execute().ToTask();
            }
        }
        finally
        {
            _isLogoutInFlight = false;
        }
    }

    private void UpdateThemeToggleIcon()
    {
        ThemeToggleIcon.Kind = ThemeSegmentedPickerHelper.IsDarkActive()
            ? MaterialIconKind.WhiteBalanceSunny
            : MaterialIconKind.WeatherNight;
    }

    private bool HandleInnerRouterBack()
    {
        if (ViewModel is not { Router.NavigationStack.Count: > 1 } vm)
            return false;

        vm.Router.NavigateBack.Execute().Subscribe();
        return true;
    }
}
