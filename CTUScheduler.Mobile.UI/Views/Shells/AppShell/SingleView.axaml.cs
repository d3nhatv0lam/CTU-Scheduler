using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSettingService;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;

namespace CTUScheduler.Mobile.UI.Views.Shells.AppShell;

public partial class SingleView : UserControl
{
    private readonly IAppBootstrapService? _bootstrapService;
    private readonly IUserSettingService? _userSettingService;
    private readonly IThemeService? _themeService;
    private readonly IBackNavigationCoordinator? _backNavigationCoordinator;
    private TopLevel? _hookedTopLevel;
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
        IThemeService themeService,
        IBackNavigationCoordinator backNavigationCoordinator) : this()
    {
        ArgumentNullException.ThrowIfNull(mainViewModel);
        ArgumentNullException.ThrowIfNull(bootstrapService);
        ArgumentNullException.ThrowIfNull(rootContent);
        ArgumentNullException.ThrowIfNull(userSettingService);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);

        DataContext = mainViewModel;
        _bootstrapService = bootstrapService;
        _userSettingService = userSettingService;
        _themeService = themeService;
        _backNavigationCoordinator = backNavigationCoordinator;

        if (rootContent.DataContext is null)
        {
            rootContent.DataContext = mainViewModel;
        }

        MainContentHost.Content = rootContent;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.InsetsManager is { } insetsManager)
        {
            insetsManager.DisplayEdgeToEdgePreference = true;
        }

        AttachBackNavigation(topLevel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        DetachBackNavigation();
        base.OnDetachedFromVisualTree(e);
    }

    private void AttachBackNavigation(TopLevel? topLevel)
    {
        if (_backNavigationCoordinator is null || topLevel is null || ReferenceEquals(_hookedTopLevel, topLevel))
            return;

        DetachBackNavigation();
        _hookedTopLevel = topLevel;
        _hookedTopLevel.BackRequested += OnBackRequested;
    }

    private void DetachBackNavigation()
    {
        if (_hookedTopLevel is null)
            return;

        _hookedTopLevel.BackRequested -= OnBackRequested;
        _hookedTopLevel = null;
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (_backNavigationCoordinator?.HandleBackRequest() == true)
        {
            e.Handled = true;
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
        if (_userSettingService is null || _themeService is null)
            return;

        _themeService.SetTheme(_userSettingService.CurrentAppearanceSettings.Theme);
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
