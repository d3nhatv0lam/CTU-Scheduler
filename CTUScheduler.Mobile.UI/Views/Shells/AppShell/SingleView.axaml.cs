using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSettingService;
using CTUScheduler.Core.Models.Settings;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;

namespace CTUScheduler.Mobile.UI.Views.Shells.AppShell;

public partial class SingleView : UserControl
{
    private readonly IAppBootstrapService? _bootstrapService;
    private readonly IUserSettingService? _userSettingService;
    private readonly IThemeService? _themeService;
    private CancellationTokenSource? _bootstrapCts;
    private bool _bootstrapCompleted;
    private bool _bootstrapRunning;

    public SingleView()
    {
        InitializeComponent();
    }

    public SingleView(
        MainViewModel mainViewModel,
        IAppBootstrapService bootstrapService,
        Control rootContent,
        IUserSettingService userSettingService,
        IThemeService themeService) : this()
    {
        ArgumentNullException.ThrowIfNull(mainViewModel);
        ArgumentNullException.ThrowIfNull(bootstrapService);
        ArgumentNullException.ThrowIfNull(rootContent);
        ArgumentNullException.ThrowIfNull(userSettingService);
        ArgumentNullException.ThrowIfNull(themeService);

        DataContext = mainViewModel;
        _bootstrapService = bootstrapService;
        _userSettingService = userSettingService;
        _themeService = themeService;

        if (rootContent.DataContext is null)
        {
            rootContent.DataContext = mainViewModel;
        }

        MainContentHost.Content = rootContent;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        if (TopLevel.GetTopLevel(this)?.InsetsManager is { } insetsManager)
        {
            insetsManager.DisplayEdgeToEdgePreference = true;
        }
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        if (_bootstrapService is null)
        {
            BootstrapOverlay.IsVisible = false;
            return;
        }

        if (!_bootstrapCompleted && !_bootstrapRunning)
        {
            _ = InitializeBootstrapAsync();
        }
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        _bootstrapCts?.Cancel();
        _bootstrapCts?.Dispose();
        _bootstrapCts = null;
        base.OnUnloaded(e);
    }

    private void OnRetryBootstrapClick(object? sender, RoutedEventArgs e)
    {
        if (_bootstrapService is null || _bootstrapRunning)
            return;

        _ = InitializeBootstrapAsync();
    }

    private async Task InitializeBootstrapAsync()
    {
        if (_bootstrapService is null || _bootstrapRunning)
            return;

        _bootstrapRunning = true;
        _bootstrapCts?.Cancel();
        _bootstrapCts?.Dispose();
        _bootstrapCts = new CancellationTokenSource();

        ShowLoadingState();

        try
        {
            await _bootstrapService.InitializeAsync(_bootstrapCts.Token);
            ApplyPersistedTheme();
            _bootstrapCompleted = true;
            BootstrapOverlay.IsVisible = false;
        }
        catch (OperationCanceledException)
        {
            // View unloaded while initialization was in flight.
        }
        catch (Exception ex)
        {
            ShowErrorState(ex);
        }
        finally
        {
            _bootstrapRunning = false;
        }
    }

    private void ApplyPersistedTheme()
    {
        if (_userSettingService is null || Application.Current is null)
            return;

        AppTheme persistedTheme = _userSettingService.CurrentAppearanceSettings.Theme;
        if (_themeService is not null)
        {
            _themeService.SetTheme(persistedTheme);
            return;
        }

        Application.Current.RequestedThemeVariant = persistedTheme switch
        {
            AppTheme.Dark => ThemeVariant.Dark,
            AppTheme.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default
        };
    }

    private void ShowLoadingState()
    {
        BootstrapOverlay.IsVisible = true;
        BootstrapLoadingPanel.IsVisible = true;
        BootstrapErrorPanel.IsVisible = false;
        BootstrapErrorText.Text = string.Empty;
    }

    private void ShowErrorState(Exception ex)
    {
        BootstrapOverlay.IsVisible = true;
        BootstrapLoadingPanel.IsVisible = false;
        BootstrapErrorPanel.IsVisible = true;
        BootstrapErrorText.Text = string.IsNullOrWhiteSpace(ex.Message)
            ? "Đã xảy ra sự cố khi tải dữ liệu khởi động. Vui lòng thử lại."
            : $"Đã xảy ra sự cố khi tải dữ liệu khởi động: {ex.Message}";
    }
}
