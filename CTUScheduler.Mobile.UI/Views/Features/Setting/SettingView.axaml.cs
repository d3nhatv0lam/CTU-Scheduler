using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using Avalonia;
using Avalonia.Interactivity;
using Avalonia.Styling;
using CTUScheduler.Presentation.Features.Setting.ViewModels;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Setting;

public partial class SettingView : ReactiveUserControl<SettingViewModel>
{
    private bool _isSyncingTheme;

    public SettingView()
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
        });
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
}
