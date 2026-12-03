using System;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Styling;
using CTUScheduler.AppServices.Services.UserSettingService;
using CTUScheduler.Core.Models.Settings;

namespace CTUScheduler.Presentation.Services.Theme;

public class ThemeService : IThemeService, IDisposable
{
    private readonly IUserSettingService _userSettingService;
    private readonly IDisposable _disposable;
    private bool _isApplyingTheme;

    public ThemeService(IUserSettingService userSettingService)
    {
        _userSettingService = userSettingService ?? throw new ArgumentNullException(nameof(userSettingService));

        if (Application.Current is null)
        {
            throw new InvalidOperationException("Application.Current is null.");
        }

        LoadTheme(userSettingService.CurrentAppearanceSettings.Theme);

        ThemeChanged = Observable.FromEvent<EventHandler, EventArgs>(
                h => (s, e) => h(e),
                h => Application.Current.ActualThemeVariantChanged += h,
                h => Application.Current.ActualThemeVariantChanged -= h)
            .Select(_ => MapToAppTheme(Application.Current.ActualThemeVariant))
            .Publish()
            .RefCount();

        _disposable = Application.Current
            .GetObservable(Application.RequestedThemeVariantProperty)
            .Select(variant => MapToAppTheme(variant ?? ThemeVariant.Default))
            .DistinctUntilChanged()
            .Where(newTheme => !_isApplyingTheme && userSettingService.CurrentAppearanceSettings.Theme != newTheme)
            .Subscribe(PersistTheme);
    }

    public AppTheme CurrentTheme => MapToAppTheme(Application.Current!.ActualThemeVariant);
    public AppTheme RequestedTheme => MapToAppTheme(Application.Current!.RequestedThemeVariant ?? ThemeVariant.Default);
    public IObservable<AppTheme> ThemeChanged { get; }

    public void SetTheme(AppTheme theme)
    {
        if (Application.Current is null)
            return;

        ThemeVariant targetVariant = MapToAvaloniaTheme(theme);
        _isApplyingTheme = true;
        try
        {
            if (Application.Current.RequestedThemeVariant != targetVariant)
            {
                Application.Current.RequestedThemeVariant = targetVariant;
            }

            if (_userSettingService.CurrentAppearanceSettings.Theme != theme)
            {
                PersistTheme(theme);
            }
        }
        finally
        {
            _isApplyingTheme = false;
        }
    }

    private void LoadTheme(AppTheme theme)
    {
        Application.Current!.RequestedThemeVariant = MapToAvaloniaTheme(theme);
    }

    private void PersistTheme(AppTheme theme)
    {
        _userSettingService.UpdateSettings(settings =>
            settings with
            {
                Appearance = settings.Appearance with { Theme = theme }
            });
    }

    private static ThemeVariant MapToAvaloniaTheme(AppTheme theme)
    {
        return theme switch
        {
            AppTheme.System => ThemeVariant.Default,
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }

    private static AppTheme MapToAppTheme(ThemeVariant variant)
    {
        if (variant == ThemeVariant.Light) return AppTheme.Light;
        if (variant == ThemeVariant.Dark) return AppTheme.Dark;
        return AppTheme.System;
    }

    public void Dispose()
    {
        _disposable.Dispose();
    }
}