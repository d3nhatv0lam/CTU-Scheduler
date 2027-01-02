using System;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.UserSettingService;
using CTUScheduler.Core.Models.Settings;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.Navigation.Models;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Shells.AppShell.ViewModels;

public partial class MainViewModel : ViewModelBase, IScreen, IActivatableViewModel, IViewContext, ISingletonViewModel,
    IUiDisposable
{
    private readonly CompositeDisposable _disposables = new();
    private readonly IUserInteractionService _userInteractionService;
    private readonly IUserSettingService _userSettingService;
    private readonly IAppLifecycleService _appLifecycleService;
    private readonly ILogger<MainViewModel> _logger;

    private readonly NotificationOptions _internetNotificationOptions =
        new() { Expiration = TimeSpan.FromSeconds(10), ShowIcon = true };

    private bool _isDisposed;


    public IViewContextService ViewContext { get; }

    private readonly RegionId _regionId = RegionIds.Root;
    public RoutingState Router { get; } = new();
    public ViewModelActivator Activator { get; } = new();

    [Reactive(SetModifier = AccessModifier.Private)]
    private string _windowTitle = "CTU Scheduler";

    public ReactiveCommand<Unit, Unit> OpenGithubRepoCommand { get; }


    public MainViewModel(
        IConnectivityService connectivityService,
        INavigationRegionManager navigationRegionManager,
        IViewContextService viewContextService,
        IUserInteractionService userInteractionService,
        IUserSettingService userSettingService,
        IAppLifecycleService appLifecycleService,
        IExternalLauncherService externalLauncherService,
        ISessionCoordinator sessionCoordinator,
        // invoke theme service
        IThemeService themeService,
        ILogger<MainViewModel> logger)
    {
        ViewContext = viewContextService;
        _userInteractionService = userInteractionService;
        _userSettingService = userSettingService;
        _appLifecycleService = appLifecycleService;
        _logger = logger;

        navigationRegionManager.Register(_regionId, this)
            .DisposeWith(_disposables);

        OpenGithubRepoCommand = ReactiveCommand.CreateFromTask(async () =>
            {
                await externalLauncherService.OpenUrlAsync(AppConstants.Urls.GithubRepo);
            })
            .DisposeWith(_disposables);

        if (sessionCoordinator.TryRestoreSession())
            navigationRegionManager.NavigateAndResetTo<MainShellViewModel>(_regionId);
        else
            navigationRegionManager.NavigateAndResetTo<LoginViewModel>(_regionId);

        this.WhenActivated(disposables =>
        {
            bool wasOffline = false;
            connectivityService.IsInternetAvailable
                .DistinctUntilChanged()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(isAvailable =>
                {
                    WindowTitle = isAvailable ? "CTU Scheduler" : "CTU Scheduler - No Internet";

                    if (!isAvailable)
                    {
                        wasOffline = true;
                        userInteractionService.Notification.Light.Warning("Mất kết nối internet!",
                            in _internetNotificationOptions);
                    }
                    else if (wasOffline)
                    {
                        wasOffline = false;
                        userInteractionService.Notification.Light.Success("Kết nối internet đã sẵn sàng!",
                            in _internetNotificationOptions);
                    }
                }).DisposeWith(disposables);
        });
    }

    public async Task<bool> ConfirmExitAsync()
    {
        if (_appLifecycleService.ApplicationStopping.IsCancellationRequested)
            return true;

        if (!_userSettingService.CurrentPreferences.Behavior.ConfirmBeforeExit)
            return true;

        using var confirmVm = new ConfirmDialogViewModel
        {
            Title = "Thoát ứng dụng",
            Message = "Bạn có chắc chắn muốn thoát CTU Scheduler không? Mọi thay đổi chưa lưu có thể sẽ bị mất.",
            ConfirmText = "Thoát",
            CancelText = "Ở lại",
            IsDestructive = true,
            ShowDoNotAskAgain = true
        };

        var options = new DialogOptions
        {
            SizeMode = DialogSizeMode.Content,
            CanLightDismiss = true,
            IsCloseButtonVisible = false,
            HostId = DialogIds.Root
        };

        bool isConfirmed = await _userInteractionService.Dialog
            .ShowModal<ConfirmDialogViewModel, bool>(confirmVm, options);

        if (isConfirmed && confirmVm.DoNotAskAgain)
        {
            _userSettingService.UpdateSettings(p => p with
            {
                Behavior = p.Behavior with { ConfirmBeforeExit = false }
            });
        }

        return isConfirmed;
    }

    public void Dispose()
    {
        if (_isDisposed) return;

        _disposables.Dispose();
        _logger.LogDebug("{ClassName} disposed!", nameof(MainViewModel));

        _isDisposed = true;
    }
}