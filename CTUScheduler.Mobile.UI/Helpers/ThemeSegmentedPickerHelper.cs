using System;
using System.Reactive.Disposables;
using Avalonia;
using Avalonia.Styling;
using CTUScheduler.Mobile.UI.Controls;

namespace CTUScheduler.Mobile.UI.Helpers;

internal static class ThemeSegmentedPickerHelper
{
    public static readonly string[] ThemeOptions = ["Hệ thống", "Sáng", "Tối"];

    public static IDisposable Bind(SegmentedBar bar)
    {
        bar.ItemsSource = ThemeOptions;
        SyncFromApp(bar);

        bool isSyncing = false;
        void Sync()
        {
            if (isSyncing)
                return;

            isSyncing = true;
            try
            {
                SyncFromApp(bar);
            }
            finally
            {
                isSyncing = false;
            }
        }

        IDisposable selectionSubscription = bar.GetObservable(SegmentedBar.SelectedIndexProperty)
            .Subscribe(index =>
            {
                if (isSyncing || Application.Current is null)
                    return;

                ThemeVariant target = index switch
                {
                    1 => ThemeVariant.Light,
                    2 => ThemeVariant.Dark,
                    _ => ThemeVariant.Default
                };

                if (Application.Current.RequestedThemeVariant != target)
                {
                    Application.Current.RequestedThemeVariant = target;
                }
            });

        IDisposable? appSubscription = Application.Current?
            .GetObservable(Application.RequestedThemeVariantProperty)
            .Subscribe(_ => Sync());

        return new CompositeDisposable(
            selectionSubscription,
            appSubscription ?? Disposable.Empty);
    }

    public static void SyncFromApp(SegmentedBar bar)
    {
        ThemeVariant? requested = Application.Current?.RequestedThemeVariant;
        int targetIndex = requested == ThemeVariant.Light ? 1
            : requested == ThemeVariant.Dark ? 2
            : 0;

        if (bar.SelectedIndex != targetIndex)
        {
            bar.SelectedIndex = targetIndex;
        }
    }
}
