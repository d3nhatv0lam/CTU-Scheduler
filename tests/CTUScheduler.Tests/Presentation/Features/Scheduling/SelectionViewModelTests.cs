using System;
using System.Collections.Generic;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ReactiveUI;
using ReactiveUI.Builder;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public class SelectionViewModelTests
{
    static SelectionViewModelTests()
    {
        try
        {
            RxAppBuilder.CreateReactiveUIBuilder()
                .WithCoreServices()
                .BuildApp();
        }
        catch (InvalidOperationException)
        {
        }
    }

    [Fact]
    public async Task CountsAndBadge_ExcludeShcvhtAndReactToStoreUpdates()
    {
        // Arrange
        using var storeSubject = new BehaviorSubject<IReadOnlyList<PlannedCourse>?>(null);
        var (vm, _, _, _, _) = CreateSelectionViewModel(storeSubject);

        // Assert initial empty state
        using (vm)
        {
            vm.RegisteredCoursesCount.Should().Be(0);
            vm.TotalPlannedCoursesCount.Should().Be(0);
            vm.HasRegisteredCourses.Should().BeFalse();
            vm.KeepRegisteredBadgeText.Should().Be("Chưa có môn đã đăng ký");

            // Act: push planned courses including SHCVHT and a duplicate code
            storeSubject.OnNext([
                CreatePlanned("SHCVHT", "01", isRegistered: true),
                CreatePlanned("CT101", "01", isRegistered: true),
                CreatePlanned("ct101", null, isRegistered: false),
                CreatePlanned("CT102", null, isRegistered: false),
                CreatePlanned("CT103", "02", isRegistered: true)
            ]);

            await vm.WhenAnyValue(x => x.KeepRegisteredBadgeText)
                .FirstAsync(text => text == "Giữ 2/3 môn đã đăng ký")
                .Timeout(TimeSpan.FromSeconds(2));

            // Assert updated reactive counts
            vm.RegisteredCoursesCount.Should().Be(2);
            vm.TotalPlannedCoursesCount.Should().Be(3);
            vm.HasRegisteredCourses.Should().BeTrue();
            vm.KeepRegisteredBadgeText.Should().Be("Giữ 2/3 môn đã đăng ký");
        }
    }

    [Fact]
    public async Task KeepRegisteredSelectionCommand_RespectsCanExecuteAndNavigatesWithStrategy()
    {
        // Arrange
        using var storeSubject = new BehaviorSubject<IReadOnlyList<PlannedCourse>?>([
            CreatePlanned("CT101", null, isRegistered: false)
        ]);
        var (vm, nav, _, _, keepRegisteredStrategy) = CreateSelectionViewModel(storeSubject);

        using (vm)
        {
            var canExecuteBefore = await vm.KeepRegisteredSelectionCommand.CanExecute.FirstAsync();
            canExecuteBefore.Should().BeFalse();

            // Act
            storeSubject.OnNext([CreatePlanned("CT101", "01", isRegistered: true)]);
            var canExecuteAfter = await vm.KeepRegisteredSelectionCommand.CanExecute
                .FirstAsync(canExecute => canExecute)
                .Timeout(TimeSpan.FromSeconds(2));
            await vm.KeepRegisteredSelectionCommand.Execute().FirstAsync();

            // Assert
            canExecuteAfter.Should().BeTrue();
            await nav.Received(1).NavigateTo<SchedulingWizardViewModel>(RegionIds.Scheduling, keepRegisteredStrategy);
        }
    }

    [Fact]
    public async Task RefreshPlannedCoursesCommand_WhenSuccess_ShowsSuccessToast()
    {
        // Arrange
        using var storeSubject = new BehaviorSubject<IReadOnlyList<PlannedCourse>?>(null);
        var (vm, _, registrationService, toastLight, _) = CreateSelectionViewModel(storeSubject);
        registrationService.RefreshPlannedCourseAsync(Arg.Any<CancellationToken>())
            .Returns(OperationResult.Success());

        using (vm)
        {
            // Act
            await vm.RefreshPlannedCoursesCommand.Execute().FirstAsync();

            // Assert
            toastLight.Received(1).Success(Arg.Is<object>(m => m.ToString()!.Contains("HTQL")), in Arg.Any<NotificationOptions>());
        }
    }

    [Fact]
    public async Task RefreshPlannedCoursesCommand_WhenUnauthorized_ClosesDialogAndNavigatesToLogin()
    {
        // Arrange
        using var storeSubject = new BehaviorSubject<IReadOnlyList<PlannedCourse>?>(null);
        var (vm, nav, registrationService, toastLight, _) = CreateSelectionViewModel(storeSubject);
        registrationService.RefreshPlannedCourseAsync(Arg.Any<CancellationToken>())
            .Returns(OperationResult.Failed("Phiên hết hạn", kind: OperationFailureReason.Unauthorized));

        var closed = false;
        using (vm)
        using (vm.CloseInteraction.RegisterHandler(ctx =>
               {
                   closed = true;
                   ctx.SetOutput(Unit.Default);
               }))
        {
            // Act
            await vm.RefreshPlannedCoursesCommand.Execute().FirstAsync();

            // Assert
            closed.Should().BeTrue();
            toastLight.Received(1).Error(Arg.Is<object>(m => m.ToString()!.Contains("Phiên hết hạn")), in Arg.Any<NotificationOptions>());
            await nav.Received(1).NavigateAndResetTo<LoginViewModel>(RegionIds.Root);
        }
    }

    [Fact]
    public async Task RefreshPlannedCoursesCommand_WhenUserCancelled_DoesNotShowToast()
    {
        // Arrange
        using var storeSubject = new BehaviorSubject<IReadOnlyList<PlannedCourse>?>(null);
        var (vm, nav, registrationService, toastLight, _) = CreateSelectionViewModel(storeSubject);
        registrationService.RefreshPlannedCourseAsync(Arg.Any<CancellationToken>())
            .Returns(OperationResult.Failed("Đã hủy", kind: OperationFailureReason.UserAction));

        using (vm)
        {
            // Act
            await vm.RefreshPlannedCoursesCommand.Execute().FirstAsync();

            // Assert
            toastLight.DidNotReceiveWithAnyArgs().Error(default!, in Arg.Any<NotificationOptions>());
            toastLight.DidNotReceiveWithAnyArgs().Success(default!, in Arg.Any<NotificationOptions>());
            await nav.DidNotReceiveWithAnyArgs().NavigateAndResetTo<LoginViewModel>(default!);
        }
    }

    [Fact]
    public async Task SchedulingWizardViewModel_UpdatesBtnBackContentAndShowsLoadWarnings()
    {
        // Arrange
        var screen = Substitute.For<IScreen>();
        var nav = Substitute.For<INavigationRegionManager>();
        var (userInteraction, toastLight) = CreateUserInteractionMock();
        var warningShown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        toastLight
            .When(x => x.Warning(Arg.Any<object>(), in Arg.Any<NotificationOptions>()))
            .Do(_ => warningShown.TrySetResult());
        var step1 = Substitute.For<IWizardStep>();
        var step2 = Substitute.For<IWizardStep>();
        var strategy = new StubWarningStrategy(
            Substitute.For<IViewModelFactory>(),
            [step1, step2],
            "Không tìm thấy nhóm đã đăng ký cho CT101");

        using var wizard = new SchedulingWizardViewModel(
            screen,
            strategy,
            nav,
            userInteraction,
            NullLogger<SchedulingWizardViewModel>.Instance);

        // Assert initial Step 1 label
        wizard.BtnBackContent.Should().Be("Quay lại");

        // Act: load steps and advance to Step 2
        await wizard.LoadStepsCommand.Execute().FirstAsync();
        await warningShown.Task.WaitAsync(TimeSpan.FromSeconds(2));
        wizard.CurrentStepIndex = 1;

        // Assert warning toast shown once and Step 2 label updated
        toastLight.Received(1).Warning(
            Arg.Is<object>(m => m.ToString()!.Contains("CT101")),
            in Arg.Any<NotificationOptions>());
        wizard.BtnBackContent.Should().Be("Chỉnh môn / nhóm");
    }

    private static (
        SelectionViewModel ViewModel,
        INavigationRegionManager Nav,
        ICourseRegistrationService RegistrationService,
        INotificationTypeAccessor ToastLight,
        KeepRegisteredSchedulingStrategy KeepRegisteredStrategy) CreateSelectionViewModel(
        BehaviorSubject<IReadOnlyList<PlannedCourse>?> storeSubject)
    {
        var screen = Substitute.For<IScreen>();
        var nav = Substitute.For<INavigationRegionManager>();
        var factory = Substitute.For<IViewModelFactory>();
        var catalog = Substitute.For<ICourseCatalogService>();
        var store = Substitute.For<IPlannedCourseStore>();
        store.Changed.Returns(storeSubject.AsObservable());
        store.Current.Returns(_ => storeSubject.Value);

        var registrationService = Substitute.For<ICourseRegistrationService>();
        var (userInteraction, toastLight) = CreateUserInteractionMock();

        var loader = new PlannedCourseLoader(
            catalog, registrationService, store, NullLogger<PlannedCourseLoader>.Instance);
        var manual = new ManualSchedulingStrategy(factory);
        var quick = new QuickSchedulingStrategy(factory, loader);
        var keepRegistered = new KeepRegisteredSchedulingStrategy(factory, loader);

        var vm = new SelectionViewModel(
            screen,
            nav,
            manual,
            quick,
            keepRegistered,
            store,
            registrationService,
            userInteraction);

        return (vm, nav, registrationService, toastLight, keepRegistered);
    }

    private static (IUserInteractionService UserInteraction, INotificationTypeAccessor ToastLight) CreateUserInteractionMock()
    {
        var toastLight = Substitute.For<INotificationTypeAccessor>();
        var toast = Substitute.For<IToastService>();
        toast.Light.Returns(toastLight);
        var userInteraction = Substitute.For<IUserInteractionService>();
        userInteraction.Toast.Returns(toast);
        return (userInteraction, toastLight);
    }

    private static PlannedCourse CreatePlanned(string code, string? group, bool isRegistered) =>
        new(code, $"Course {code}", 3, group, null, null, null, isRegistered);

    private sealed class StubWarningStrategy(
        IViewModelFactory factory,
        IWizardStep[] steps,
        string warningMessage) : SchedulingStrategy(factory)
    {
        public override string Name => nameof(StubWarningStrategy);
        public override int StartStepIndex => 0;

        public override Task<IWizardStep[]> CreateStepsAsync(
            SchedulingWizardContext context,
            CompositeDisposable disposables,
            CancellationToken cancellationToken = default)
        {
            context.AddLoadWarning(warningMessage);
            return Task.FromResult(steps);
        }
    }
}
