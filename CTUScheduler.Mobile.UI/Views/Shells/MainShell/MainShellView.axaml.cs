using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using Avalonia.Interactivity;
using CTUScheduler.Mobile.UI.Helpers;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Shells.MainShell;

public partial class MainShellView : ReactiveUserControl<MainShellViewModel>
{
    private readonly IBackNavigationCoordinator? _backNavigationCoordinator;

    public MainShellView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            ThemeSegmentedPickerHelper
                .Bind(ThemeSegmentedBar)
                .DisposeWith(disposables);

            if (_backNavigationCoordinator is not null)
            {
                _backNavigationCoordinator
                    .RegisterHandler(150, HandleInnerRouterBack)
                    .DisposeWith(disposables);
            }
        });
    }

    [ActivatorUtilitiesConstructor]
    public MainShellView(IBackNavigationCoordinator? backNavigationCoordinator = null) : this()
    {
        _backNavigationCoordinator = backNavigationCoordinator;
        if (backNavigationCoordinator is not null)
        {
            AccountSheet.BackNavigationCoordinator = backNavigationCoordinator;
        }
    }

    private void OnOpenAccountSheetClick(object? sender, RoutedEventArgs e)
    {
        ThemeSegmentedPickerHelper.SyncFromApp(ThemeSegmentedBar);
        AccountSheet.Open();
    }

    private void OnAccountLogoutClick(object? sender, RoutedEventArgs e)
    {
        AccountSheet.Close();
    }

    private bool HandleInnerRouterBack()
    {
        if (ViewModel is not { Router.NavigationStack.Count: > 1 } vm)
            return false;

        vm.Router.NavigateBack.Execute().Subscribe();
        return true;
    }
}
