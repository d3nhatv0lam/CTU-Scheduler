using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared.Results;
using System.Reactive;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using CTUScheduler.Presentation.Shells.MainShell.Models;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Shells.MainShell.ViewModels;

public partial class MainShellViewModel : SessionSyncViewModelBase, IScreen, IRoutableViewModel
{
    [Reactive] private NavigationItem? _selectedItem;
    [Reactive] private string _userName = "họ tên";
    [Reactive] private string _userMSSV = "MSSV";
    [ObservableAsProperty] private string _title = "CTU Scheduler";

    public string UrlPathSegment => nameof(MainShellViewModel);
    public RoutingState Router { get; } = new();
    public IScreen HostScreen { get; }
    public string AppVersion { get; }
    public IReadOnlyList<NavigationItem> NavigationItems { get; }
    public ReactiveCommand<Unit, Unit> LogoutCommand { get; }


    public MainShellViewModel(IScreen hostScreen,
        INavigationRegionManager navigationRegionManager,
        ISessionCoordinator sessionCoordinator,
        IUserInteractionService userInteractionService,
        ICtuSessionAccessor ctuSessionAccessor,
        IConnectivityService connectivityService,
        IUpdateService updateService,
        MainShellNavigationOptions navigationOptions,
        ILogger<MainShellViewModel> logger) : base(userInteractionService,
        navigationRegionManager, connectivityService, logger)
    {
        ArgumentNullException.ThrowIfNull(updateService);
        ArgumentNullException.ThrowIfNull(navigationOptions);
        HostScreen = hostScreen;
        AppVersion = $"v{updateService.CurrentVersion}";

        NavigationRegionManager.Register(RegionIds.Main, this)
            .DisposeWith(Disposables);

        NavigationItems = navigationOptions.Items;

        ctuSessionAccessor.Changed
            .WhereNotNull()
            .Select(x => x.Profile)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(profile =>
            {
                UserName = profile.Name;
                UserMSSV = profile.Mssv;
            })
            .DisposeWith(Disposables);

        ctuSessionAccessor.Changed
            .Where(x => x is null)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ =>
            {
                UserName = _userName;
                UserMSSV = _userMSSV;
            })
            .DisposeWith(Disposables);

        this.WhenAnyValue(x => x.SelectedItem)
            .WhereNotNull()
            .DistinctUntilChanged()
            .Select(item => Observable.FromAsync(() => NavigatePageAsync(item)))
            .Switch()
            .Subscribe()
            .DisposeWith(Disposables);

        _titleHelper = this.WhenAnyValue(x => x.SelectedItem)
            .WhereNotNull()
            .Select(x => x.Title)
            .ToProperty(this, nameof(Title))
            .DisposeWith(Disposables);

        SelectedItem = NavigationItems[0];
        // SelectedItem = NavigationItems[1];

        LogoutCommand = ReactiveCommand.CreateFromTask(async () =>
        {
            using var confirmViewModel = new ConfirmDialogViewModel
            {
                Title = "Đăng xuất",
                Message = "Bạn có chắc chắn muốn đăng xuất ?",
                ConfirmText = "Đăng xuất",
                CancelText = "Không",
                IsDestructive = true
            };

            var options = new DialogOptions()
            {
                SizeMode = DialogSizeMode.Content,
                CanLightDismiss = true,
                IsCloseButtonVisible = false,
                HostId = DialogIds.Root
            };

            bool isAcceptLogout =
                await UserInteractionService.Dialog.ShowModal<ConfirmDialogViewModel, bool>(confirmViewModel,
                    options);

            if (isAcceptLogout)
            {
                await NavigationRegionManager.NavigateAndResetTo<LoginViewModel>(RegionIds.Root);
                await sessionCoordinator.EndSessionAsync();
            }
        }).DisposeWith(Disposables);
    }


    private async Task NavigatePageAsync(NavigationItem item)
    {
        try
        {
            await NavigationRegionManager.NavigateAndResetTo(RegionIds.Main, item.ViewModelType);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Điều hướng tới trang {PageType} thất bại.", item.ViewModelType.Name);
        }
    }

    protected override Task<OperationResult> ExecuteSyncTaskAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(OperationResult.Success());
    }
}
