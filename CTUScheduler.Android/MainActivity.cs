using System;
using AndroidX.Activity.Result;
using AndroidX.Activity.Result.Contract;
using AndroidX.Core.View;
using Avalonia.Android;
using CTUScheduler.Presentation.Shared.Behaviors;
using AndroidBundle = global::Android.OS.Bundle;
using AndroidConfiguration = global::Android.Content.Res.Configuration;
using AndroidConfigChanges = global::Android.Content.PM.ConfigChanges;
using AndroidIntent = global::Android.Content.Intent;
using AndroidResult = global::Android.App.Result;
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
    private ActivityResultLauncher? _createDocumentLauncher;
    private Action<AndroidIntent>? _launchCreateDocumentAction;

    protected override void OnCreate(AndroidBundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        _createDocumentLauncher = RegisterForActivityResult(
            new ActivityResultContracts.StartActivityForResult(),
            new DocumentSaveResultCallback(OnDocumentSaveActivityResult));

        _launchCreateDocumentAction = intent => RunOnUiThread(() => _createDocumentLauncher?.Launch(intent));
        (Application as MainApplication)?.DocumentSaveLauncher.AttachLauncher(_launchCreateDocumentAction);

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
        if (_launchCreateDocumentAction is not null)
        {
            (Application as MainApplication)?.DocumentSaveLauncher.DetachLauncher(_launchCreateDocumentAction);
            _launchCreateDocumentAction = null;
        }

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

    private void OnDocumentSaveActivityResult(ActivityResult? result)
    {
        var resultCode = result is not null ? (AndroidResult)result.ResultCode : AndroidResult.Canceled;
        (Application as MainApplication)?.DocumentSaveLauncher.CompleteResult(resultCode, result?.Data);
    }

    private sealed class DocumentSaveResultCallback : Java.Lang.Object, IActivityResultCallback
    {
        private readonly Action<ActivityResult?> _onResult;

        public DocumentSaveResultCallback(Action<ActivityResult?> onResult)
        {
            _onResult = onResult;
        }

        public void OnActivityResult(Java.Lang.Object? result)
        {
            _onResult(result as ActivityResult);
        }
    }
}
