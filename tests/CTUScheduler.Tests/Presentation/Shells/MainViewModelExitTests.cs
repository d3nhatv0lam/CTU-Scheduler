using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.UserSettingService;
using CTUScheduler.Core.Models.Settings;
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
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using ReactiveUI;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Shells;

public class MainViewModelExitTests
{
    private readonly IConnectivityService _connectivityService;
    private readonly INavigationRegionManager _navigationRegionManager;
    private readonly IViewContextService _viewContextService;
    private readonly IUserInteractionService _userInteractionService;
    private readonly IDialogService _dialogService;
    private readonly IUserSettingService _userSettingService;
    private readonly IAppLifecycleService _appLifecycleService;
    private readonly IExternalLauncherService _externalLauncherService;
    private readonly IThemeService _themeService;
    private readonly ISessionCoordinator _sessionCoordinator = Substitute.For<ISessionCoordinator>();
    private readonly ILogger<MainViewModel> _logger;

    public MainViewModelExitTests()
    {
        _connectivityService = Substitute.For<IConnectivityService>();
        _connectivityService.IsInternetAvailable.Returns(Observable.Return(true));

        _navigationRegionManager = Substitute.For<INavigationRegionManager>();
        _navigationRegionManager.Register(Arg.Any<RegionId>(), Arg.Any<IScreen>())
            .Returns(Substitute.For<IDisposable>());
        var cachingNav = Substitute.For<ICachingNavigationService>();
        _navigationRegionManager.Get(Arg.Any<RegionId>()).Returns(cachingNav);

        _viewContextService = Substitute.For<IViewContextService>();
        
        _dialogService = Substitute.For<IDialogService>();
        _userInteractionService = Substitute.For<IUserInteractionService>();
        _userInteractionService.Dialog.Returns(_dialogService);

        _userSettingService = Substitute.For<IUserSettingService>();
        _userSettingService.CurrentPreferences.Returns(new UserPreferences
        {
            Behavior = new BehaviorSettings { ConfirmBeforeExit = true }
        });

        _appLifecycleService = Substitute.For<IAppLifecycleService>();
        _appLifecycleService.ApplicationStopping.Returns(CancellationToken.None);

        _externalLauncherService = Substitute.For<IExternalLauncherService>();
        _themeService = Substitute.For<IThemeService>();
        _logger = Substitute.For<ILogger<MainViewModel>>();
    }

    private MainViewModel CreateViewModel()
    {
        return new MainViewModel(
            _connectivityService,
            _navigationRegionManager,
            _viewContextService,
            _userInteractionService,
            _userSettingService,
            _appLifecycleService,
            _externalLauncherService,
            _sessionCoordinator,
            _themeService,
            _logger);
    }

    [Theory]
    [InlineData(true, typeof(MainShellViewModel))]
    [InlineData(false, typeof(LoginViewModel))]
    public void Constructor_NavigatesAccordingToRestoredSession(bool isRestored, Type expectedViewModel)
    {
        _sessionCoordinator.TryRestoreSession().Returns(isRestored);

        using var vm = CreateViewModel();

        _navigationRegionManager.Get(RegionIds.Root).ReceivedCalls()
            .SelectMany(call => call.GetArguments().Concat(call.GetMethodInfo().GetGenericArguments()))
            .OfType<Type>()
            .Should().Equal(expectedViewModel);
    }

    [Fact]
    public async Task ConfirmExitAsync_WhenApplicationStopping_ReturnsTrueWithoutDialog()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        _appLifecycleService.ApplicationStopping.Returns(cts.Token);

        var vm = CreateViewModel();

        // Act
        var result = await vm.ConfirmExitAsync();

        // Assert
        result.Should().BeTrue();
        await _dialogService.DidNotReceiveWithAnyArgs()
            .ShowModal<ConfirmDialogViewModel, bool>(default!, default);
    }

    [Fact]
    public async Task ConfirmExitAsync_WhenConfirmBeforeExitIsFalse_ReturnsTrueWithoutDialog()
    {
        // Arrange
        _userSettingService.CurrentPreferences.Returns(new UserPreferences
        {
            Behavior = new BehaviorSettings { ConfirmBeforeExit = false }
        });

        var vm = CreateViewModel();

        // Act
        var result = await vm.ConfirmExitAsync();

        // Assert
        result.Should().BeTrue();
        await _dialogService.DidNotReceiveWithAnyArgs()
            .ShowModal<ConfirmDialogViewModel, bool>(default!, default);
    }

    [Fact]
    public async Task ConfirmExitAsync_WhenUserCancels_ReturnsFalseAndDoesNotUpdateSettings()
    {
        // Arrange
        _dialogService.ShowModal<ConfirmDialogViewModel, bool>(
                Arg.Any<ConfirmDialogViewModel>(),
                Arg.Any<DialogOptions>())
            .Returns(Task.FromResult(false));

        var vm = CreateViewModel();

        // Act
        var result = await vm.ConfirmExitAsync();

        // Assert
        result.Should().BeFalse();
        _userSettingService.DidNotReceive().UpdateSettings(Arg.Any<Func<UserPreferences, UserPreferences>>());
    }

    [Fact]
    public async Task ConfirmExitAsync_WhenUserConfirms_WithoutTickingDoNotAskAgain_ReturnsTrueAndDoesNotUpdateSettings()
    {
        // Arrange
        _dialogService.ShowModal<ConfirmDialogViewModel, bool>(
                Arg.Any<ConfirmDialogViewModel>(),
                Arg.Any<DialogOptions>())
            .Returns(callInfo =>
            {
                var dialogVm = callInfo.Arg<ConfirmDialogViewModel>();
                dialogVm.ShowDoNotAskAgain.Should().BeTrue();
                dialogVm.DoNotAskAgain = false;
                return Task.FromResult(true);
            });

        var vm = CreateViewModel();

        // Act
        var result = await vm.ConfirmExitAsync();

        // Assert
        result.Should().BeTrue();
        _userSettingService.DidNotReceive().UpdateSettings(Arg.Any<Func<UserPreferences, UserPreferences>>());
    }

    [Fact]
    public async Task ConfirmExitAsync_WhenUserConfirms_AndTicksDoNotAskAgain_UpdatesSettingsAndReturnsTrue()
    {
        // Arrange
        _dialogService.ShowModal<ConfirmDialogViewModel, bool>(
                Arg.Any<ConfirmDialogViewModel>(),
                Arg.Any<DialogOptions>())
            .Returns(callInfo =>
            {
                var dialogVm = callInfo.Arg<ConfirmDialogViewModel>();
                dialogVm.ShowDoNotAskAgain.Should().BeTrue();
                dialogVm.DoNotAskAgain = true;
                return Task.FromResult(true);
            });

        var vm = CreateViewModel();

        // Act
        var result = await vm.ConfirmExitAsync();

        // Assert
        result.Should().BeTrue();
        _userSettingService.Received(1).UpdateSettings(Arg.Any<Func<UserPreferences, UserPreferences>>());

        // Verify updateFunc modifies ConfirmBeforeExit to false
        var updateCall = _userSettingService.ReceivedCalls()
            .First(c => c.GetMethodInfo().Name == nameof(IUserSettingService.UpdateSettings));
        var updateFunc = (Func<UserPreferences, UserPreferences>)updateCall.GetArguments()[0]!;

        var initialPrefs = new UserPreferences
        {
            Behavior = new BehaviorSettings { ConfirmBeforeExit = true }
        };
        var updatedPrefs = updateFunc(initialPrefs);
        updatedPrefs.Behavior.ConfirmBeforeExit.Should().BeFalse();
    }

    [Fact]
    public async Task Activation_DoesNotEmitStartupInternetNotificationWhenInitiallyOnline_AndNotifiesOnDropAndRecovery()
    {
        // Arrange
        using var connectivitySubject = new BehaviorSubject<bool>(true);
        _connectivityService.IsInternetAvailable.Returns(connectivitySubject);

        var warningReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recoveryReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var notificationProxy = Substitute.For<INotificationTypeAccessor>();
        notificationProxy
            .When(x => x.Warning("Mất kết nối internet!", Arg.Any<NotificationOptions>()))
            .Do(_ => warningReceived.TrySetResult());
        notificationProxy
            .When(x => x.Success("Kết nối internet đã sẵn sàng!", Arg.Any<NotificationOptions>()))
            .Do(_ => recoveryReceived.TrySetResult());

        var notificationService = Substitute.For<INotificationService>();
        notificationService.Light.Returns(notificationProxy);
        _userInteractionService.Notification.Returns(notificationService);

        using var vm = CreateViewModel();

        // Act 1: Activate while online
        using var activation = vm.Activator.Activate();
        await Observable.Return(System.Reactive.Unit.Default).ObserveOn(RxSchedulers.MainThreadScheduler).ToTask();

        // Assert 1: No startup spam
        notificationProxy.DidNotReceiveWithAnyArgs().Success(default!, default(NotificationOptions));
        notificationProxy.DidNotReceiveWithAnyArgs().Warning(default!, default(NotificationOptions));

        // Act 2: Drop connection
        connectivitySubject.OnNext(false);
        await warningReceived.Task.WaitAsync(TimeSpan.FromSeconds(2));
        notificationProxy.Received(1).Warning("Mất kết nối internet!", Arg.Any<NotificationOptions>());

        // Act 3: Recover connection
        connectivitySubject.OnNext(true);
        await recoveryReceived.Task.WaitAsync(TimeSpan.FromSeconds(2));
        notificationProxy.Received(1).Success("Kết nối internet đã sẵn sàng!", Arg.Any<NotificationOptions>());
    }
}
