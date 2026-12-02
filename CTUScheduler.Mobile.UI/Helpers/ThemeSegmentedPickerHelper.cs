using System;
using System.Reactive.Disposables;
using Avalonia;
using Avalonia.Styling;
using CTUScheduler.Core.Models.Settings;
using CTUScheduler.Mobile.UI.Controls;
using CTUScheduler.Presentation.Services.Theme;

namespace CTUScheduler.Mobile.UI.Helpers;

internal static class ThemeSegmentedPickerHelper
{
    public static readonly string[] ThemeOptions = ["Hệ thống", "Sáng", "Tối"];

    public static IDisposable Bind(SegmentedBar bar, IThemeService? themeService = null)
    {
        bar.ItemsSource = ThemeOptions;

        bool isSyncing = false;
        void Sync()
        {
            if (isSyncing)
                return;

            isSyncing = true;
            try
            {
                SyncFromApp(bar, themeService);
            }
            finally
            {
                isSyncing = false;
            }
        }

        Sync();

        IDisposable selectionSubscription = bar.GetObservable(SegmentedBar.SelectedIndexProperty)
            .Subscribe(index =>
            {
                if (isSyncing || Application.Current is null || index < 0)
                    return;

                AppTheme appTheme = index switch
                {
                    1 => AppTheme.Light,
                    2 => AppTheme.Dark,
                    _ => AppTheme.System
                };

                isSyncing = true;
                try
                {
                    ApplyTheme(appTheme, themeService);
                }
                finally
                {
                    isSyncing = false;
                }
            });

        IDisposable? appSubscription = Application.Current?
            .GetObservable(Application.RequestedThemeVariantProperty)
            .Subscribe(_ => Sync());

        void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Sync();
        bar.AttachedToVisualTree += OnAttached;

        return new CompositeDisposable(
            selectionSubscription,
            appSubscription ?? Disposable.Empty,
            Disposable.Create((bar, (EventHandler<VisualTreeAttachmentEventArgs>)OnAttached),
                static state => state.bar.AttachedToVisualTree -= state.Item2));
    }

    public static void SyncFromApp(SegmentedBar bar, IThemeService? themeService = null)
    {
        AppTheme active = themeService?.RequestedTheme ?? GetAppRequestedTheme();
        int targetIndex = active switch
        {
            AppTheme.Light => 1,
            AppTheme.Dark => 2,
            _ => 0
        };

        if (bar.SelectedIndex != targetIndex)
        {
            bar.SelectedIndex = targetIndex;
        }
    }

    public static AppTheme CycleLightDark(IThemeService? themeService = null)
    {
        bool currentlyDark = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        AppTheme next = currentlyDark ? AppTheme.Light : AppTheme.Dark;
        ApplyTheme(next, themeService);
        return next;
    }

    public static bool IsDarkActive() =>
        Application.Current?.ActualThemeVariant == ThemeVariant.Dark;

    private static void ApplyTheme(AppTheme theme, IThemeService? themeService)
    {
        if (themeService is not null)
        {
            themeService.SetTheme(theme);
            return;
        }

        if (Application.Current is null)
            return;

        ThemeVariant target = theme switch
        {
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };

        if (Application.Current.RequestedThemeVariant != target)
        {
            Application.Current.RequestedThemeVariant = target;
        }
    }

    private static AppTheme GetAppRequestedTheme()
    {
        ThemeVariant? requested = Application.Current?.RequestedThemeVariant;
        if (requested == ThemeVariant.Light) return AppTheme.Light;
        if (requested == ThemeVariant.Dark) return AppTheme.Dark;
        return AppTheme.System;
    }
}
