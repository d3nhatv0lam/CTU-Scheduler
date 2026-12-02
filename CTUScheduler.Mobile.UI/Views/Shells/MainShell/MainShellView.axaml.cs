using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Shells.MainShell;

public partial class MainShellView : ReactiveUserControl<MainShellViewModel>
{
    private readonly IBackNavigationCoordinator? _backNavigationCoordinator;
    private bool _isSyncingTheme;

    public MainShellView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            SyncThemeToggleFromApp();

            if (Application.Current is { } app)
            {
                app.ActualThemeVariantChanged += OnActualThemeVariantChanged;
                Disposable.Create(
                        (app, handler: new EventHandler(OnActualThemeVariantChanged)),
                        static state => state.app.ActualThemeVariantChanged -= state.handler)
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
        SyncThemeToggleFromApp();
        AccountSheet.Open();
    }

    private void OnAccountLogoutClick(object? sender, RoutedEventArgs e)
    {
        AccountSheet.Close();
    }

    private void OnThemeToggleChanged(object? sender, RoutedEventArgs e)
    {
        if (_isSyncingTheme || Application.Current is null)
            return;

        bool isDark = ThemeToggleSwitch.IsChecked == true;
        Application.Current.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs e)
    {
        SyncThemeToggleFromApp();
    }

    private void SyncThemeToggleFromApp()
    {
        if (_isSyncingTheme || Application.Current is null)
            return;

        _isSyncingTheme = true;
        try
        {
            ThemeToggleSwitch.IsChecked = Application.Current.ActualThemeVariant == ThemeVariant.Dark;
        }
        finally
        {
            _isSyncingTheme = false;
        }
    }

    private bool HandleInnerRouterBack()
    {
        if (ViewModel is not { Router.NavigationStack.Count: > 1 } vm)
            return false;

        vm.Router.NavigateBack.Execute().Subscribe();
        return true;
    }
}
