using System;
using AndroidX.Core.View;
using Avalonia.Android;
using CTUScheduler.Presentation.Shared.Behaviors;
using AndroidBundle = global::Android.OS.Bundle;
using AndroidConfiguration = global::Android.Content.Res.Configuration;
using AndroidConfigChanges = global::Android.Content.PM.ConfigChanges;
using AndroidSettings = global::Android.Provider.Settings;
using AndroidSoftInput = global::Android.Views.SoftInput;

namespace CTUScheduler.Android;

[global::Android.App.Activity(
    Label = "CTU Scheduler",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@mipmap/ic_launcher",
    MainLauncher = true,
    ResizeableActivity = true,
    WindowSoftInputMode = AndroidSoftInput.AdjustResize,
    ConfigurationChanges = AndroidConfigChanges.Orientation
        | AndroidConfigChanges.ScreenSize
        | AndroidConfigChanges.UiMode
        | AndroidConfigChanges.ScreenLayout
        | AndroidConfigChanges.SmallestScreenSize)]
public class MainActivity : AvaloniaMainActivity
{
    private Avalonia.Application? _subscribedApp;

    protected override void OnCreate(AndroidBundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (Window is not null)
        {
            WindowCompat.SetDecorFitsSystemWindows(Window, false);
        }

        SubscribeThemeChanges();
        SyncSystemBarContrast();
        SyncReduceMotionPreference();
    }

    protected override void OnResume()
    {
        base.OnResume();

        SubscribeThemeChanges();
        SyncSystemBarContrast();
        SyncReduceMotionPreference();
    }

    public override void OnConfigurationChanged(AndroidConfiguration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        SyncSystemBarContrast();
        SyncReduceMotionPreference();
    }

    protected override void OnDestroy()
    {
        if (_subscribedApp is not null)
        {
            _subscribedApp.ActualThemeVariantChanged -= OnAppActualThemeVariantChanged;
            _subscribedApp = null;
        }

        base.OnDestroy();
    }

    private void SubscribeThemeChanges()
    {
        var app = Avalonia.Application.Current;
        if (app is null || ReferenceEquals(_subscribedApp, app))
            return;

        if (_subscribedApp is not null)
        {
            _subscribedApp.ActualThemeVariantChanged -= OnAppActualThemeVariantChanged;
        }

        _subscribedApp = app;
        _subscribedApp.ActualThemeVariantChanged += OnAppActualThemeVariantChanged;
    }

    private void OnAppActualThemeVariantChanged(object? sender, EventArgs e)
    {
        SyncSystemBarContrast();
    }

    private void SyncSystemBarContrast()
    {
        if (Window is null)
            return;

        WindowInsetsControllerCompat? insetsController = WindowCompat.GetInsetsController(Window, Window.DecorView);
        if (insetsController is null)
            return;

        bool isDark = Avalonia.Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        insetsController.AppearanceLightStatusBars = !isDark;
        insetsController.AppearanceLightNavigationBars = !isDark;
    }

    private void SyncReduceMotionPreference()
    {
        if (ContentResolver is null)
            return;

        float scale = AndroidSettings.Global.GetFloat(
            ContentResolver,
            AndroidSettings.Global.AnimatorDurationScale,
            1.0f);
        AccessibilityPreferences.IsReduceMotionEnabled = scale == 0f;
    }
}
