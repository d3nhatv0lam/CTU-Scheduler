using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.ScheduleService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using DynamicData;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ReactiveUI;
using Xunit;
using static CTUScheduler.Tests.ReactiveUiTestSetup;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public sealed class SchedulingWizardViewModelTests : IDisposable
{
    private readonly CompositeDisposable _disposables = new();
    private readonly ICourseCatalogService _catalog = Substitute.For<ICourseCatalogService>();
    private readonly ICourseRegistrationService _registration = Substitute.For<ICourseRegistrationService>();
    private readonly IPlannedCourseStore _store = Substitute.For<IPlannedCourseStore>();
    private readonly INavigationRegionManager _navigation = Substitute.For<INavigationRegionManager>();
    private readonly IUserInteractionService _userInteraction = Substitute.For<IUserInteractionService>();
    private readonly IDialogService _dialog = Substitute.For<IDialogService>();
    private readonly INotificationTypeAccessor _toast = Substitute.For<INotificationTypeAccessor>();
    private TimetableSchedulerViewModel _scheduler = null!;

    public SchedulingWizardViewModelTests()
    {
        _userInteraction.Toast.Light.Returns(_toast);
        _userInteraction.Dialog.Returns(_dialog);
        _store.Current.Returns([Planned("CT101")]);
        CatalogReturns(null, "CT101");
    }

    [Fact]
    public void Opening_LoadsPlanAndShowsScheduler()
    {
        var wizard = OpenWizard();

        WaitUntil(() => wizard.CurrentWizardStep == _scheduler);
        wizard.Context.CourseBlueprints.Count.Should().Be(1);
        wizard.HasUnsavedChanges.Should().BeFalse();
    }

    [Fact]
    public void AddingCourses_ReturnsToSchedulerOnBackAndOnDone()
    {
        var wizard = OpenWizard();
        WaitUntil(() => wizard.CurrentWizardStep == _scheduler);

        foreach (var leave in new[] { wizard.NavigateBackCommand, wizard.NavigateNextCommand })
        {
            OnUi(() => { _scheduler.AddCourseCommand.Execute().Subscribe(); });
            WaitUntil(() => wizard.CurrentWizardStep is FindCourseViewModel && _scheduler.IsAddingCourses);
            OnUi(() => { leave.Execute().Subscribe(); });
            WaitUntil(() => wizard.CurrentWizardStep == _scheduler && !_scheduler.IsAddingCourses);
        }
    }

    [Fact]
    public void LoadWarnings_AreShownOnce()
    {
        _store.Current.Returns([new PlannedCourse("CT101", "CT101", 3, "99", null, null, null, true)]);

        var wizard = OpenWizard();

        WaitUntil(() => wizard.CurrentWizardStep == _scheduler && wizard.Context.LoadWarnings.Count == 0);
        _toast.Received(1).Warning(Arg.Is<object>(m => m.ToString()!.Contains("CT101")), in Arg.Any<NotificationOptions>());
    }

    [Fact]
    public void PlanCannotBeLoaded_CoursesCanStillBeAddedManually()
    {
        PlanRefreshReturns(OperationResult.Failed("mất mạng", kind: OperationFailureReason.Network));
        _store.Current.Returns((IReadOnlyList<PlannedCourse>?)null);
        var wizard = OpenWizard();
        WaitUntil(() => wizard.HasLoadFailed);
        wizard.CurrentWizardStep.Should().BeNull();

        OnUi(() => { wizard.AddManuallyCommand.Execute().Subscribe(); });

        WaitUntil(() => wizard.CurrentWizardStep is FindCourseViewModel && !wizard.HasLoadFailed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SessionExpired_ClosesAndNavigatesToLogin(bool whileReloading)
    {
        if (!whileReloading)
            CatalogReturns(new BatchFetchAbortedException("hết hạn", kind: OperationFailureReason.Unauthorized));
        var closed = false;
        var wizard = CreateWizard();
        wizard.CloseInteraction.RegisterHandler(context =>
        {
            closed = true;
            context.SetOutput(Unit.Default);
        }).DisposeWith(_disposables);
        Activate(wizard);

        if (whileReloading)
        {
            WaitUntil(() => wizard.CurrentWizardStep == _scheduler);
            PlanRefreshReturns(OperationResult.Failed("hết hạn", kind: OperationFailureReason.Unauthorized));
            OnUi(() => { _scheduler.ReloadPlanCommand.Execute().Subscribe(_ => { }, _ => { }); });
        }

        WaitUntil(() => closed && _navigation.ReceivedCalls().Any());
        await _navigation.Received(1).NavigateAndResetTo<LoginViewModel>(RegionIds.Root);
        _toast.Received(1).Error(Arg.Any<object>(), in Arg.Any<NotificationOptions>());
    }

    [Theory]
    [InlineData(OperationFailureReason.UserAction, 0)]
    [InlineData(OperationFailureReason.Network, 1)]
    public void ReloadPlan_ReportsFailureUnlessUserCancelled(OperationFailureReason kind, int expectedToasts)
    {
        var wizard = OpenWizard();
        WaitUntil(() => wizard.CurrentWizardStep == _scheduler);
        PlanRefreshReturns(OperationResult.Failed("lỗi", kind: kind));

        ReloadPlan();

        _toast.Received(expectedToasts).Error(Arg.Any<object>(), in Arg.Any<NotificationOptions>());
        _toast.DidNotReceiveWithAnyArgs().Success(default!, in Arg.Any<NotificationOptions>());
    }

    [Fact]
    public void ReloadPlan_WithEdits_AsksBeforeDiscardingThem()
    {
        var wizard = OpenWizard();
        WaitUntil(() => _scheduler.SchedulingCourseCoordinatorVM.SchedulingCourses.Count == 1);
        PlanRefreshReturns(OperationResult.Success());
        OnUi(() => { _scheduler.SchedulingCourseCoordinatorVM.SchedulingCourses[0].Sections[1].IsSelected = false; });
        wizard.Context.HasCourseEdits.Should().BeTrue();

        ConfirmReturns(false);
        ReloadPlan();
        wizard.Context.HasCourseEdits.Should().BeTrue();

        ConfirmReturns(true);
        ReloadPlan();
        wizard.Context.HasCourseEdits.Should().BeFalse();
        _toast.Received(1).Success(Arg.Any<object>(), in Arg.Any<NotificationOptions>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ClosingWhileLoading_StopsLoading(bool whileReloading)
    {
        SchedulingWizardViewModel? wizard = null;
        if (whileReloading)
        {
            wizard = OpenWizard();
            WaitUntil(() => wizard.CurrentWizardStep == _scheduler);
            PlanRefreshReturns(OperationResult.Success());
        }

        var cancelled = new TaskCompletionSource();
        _catalog.FetchCoursesBatchAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<int?>(), Arg.Any<int?>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitForever(cancelled, call.Arg<CancellationToken>()));
        if (whileReloading) OnUi(() => { _scheduler.ReloadPlanCommand.Execute().Subscribe(); });
        wizard ??= OpenWizard();
        WaitUntil(() => wizard.Context is { TotalCourseCount: 1, LoadedCourseCount: 0 });

        OnUi(wizard.Dispose);

        // Lỗi không có ai nhận sẽ làm văng cả tiến trình test
        cancelled.Task.Wait(TimeSpan.FromSeconds(5)).Should().BeTrue();
        OnUi(() => { });
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void ClosingDialog_AsksOnlyWhenThereAreUnsavedChanges(bool hasChanges, bool confirmed, bool expectedClosed)
    {
        var wizard = OpenWizard();
        WaitUntil(() => _scheduler.SchedulingCourseCoordinatorVM.SchedulingCourses.Count == 1);
        if (hasChanges) OnUi(() => wizard.Context.CourseBlueprints.Clear());
        ConfirmReturns(confirmed);
        using var dialog = OnUi(() => new SchedulingDialogViewModel(_navigation, _userInteraction));
        OnUi(() => { dialog.Router.Navigate.Execute(wizard).Subscribe(); });
        WaitUntil(() => dialog.Router.NavigationStack.Count == 1);
        var closed = false;
        dialog.RequestClose += (_, _) => closed = true;

        Run(dialog.CloseDialogCommand);

        closed.Should().Be(expectedClosed);
        _dialog.ReceivedCalls().Should().HaveCount(hasChanges ? 1 : 0);
    }

    public void Dispose() => OnUi(_disposables.Dispose);

    private SchedulingWizardViewModel OpenWizard()
    {
        var wizard = CreateWizard();
        Activate(wizard);
        return wizard;
    }

    private void Activate(SchedulingWizardViewModel wizard) =>
        OnUi(() => wizard.Activator.Activate()).DisposeWith(_disposables);

    private SchedulingWizardViewModel CreateWizard()
    {
        var profileQuery = Substitute.For<IProfileQueryService>();
        profileQuery.ProfileUsageState.Returns(Observable.Return(new ProfileUsageState(0, 5)));
        var loader = new PlannedCourseLoader(_catalog, _registration, _store, NullLogger<PlannedCourseLoader>.Instance);
        var generator = Substitute.For<ITimetableGeneratorService>();
        generator.Generate(default!, default!).ReturnsForAnyArgs(Observable.Never<TimetableGenerationResult>());
        var factory = Substitute.For<IViewModelFactory>();
        factory.Create(typeof(FindCourseViewModel), Arg.Any<object>()).Returns(call => new FindCourseViewModel(
            call.Arg<SchedulingWizardContext>(), _catalog, _userInteraction, NullLogger<FindCourseViewModel>.Instance));
        factory.Create(typeof(TimetableSchedulerViewModel), Arg.Any<object>()).Returns(call => _scheduler =
            new TimetableSchedulerViewModel(
                call.Arg<SchedulingWizardContext>(), Substitute.For<IScheduleRegistrationService>(),
                generator, Substitute.For<IUserSessionService>(),
                Substitute.For<ICtuSessionAccessor>(), _userInteraction, profileQuery, factory, loader,
                NullLoggerFactory.Instance));

        return OnUi(() => new SchedulingWizardViewModel(Substitute.For<IScreen>(), factory, loader, _navigation,
            _userInteraction, NullLogger<SchedulingWizardViewModel>.Instance)).DisposeWith(_disposables);
    }

    private void ReloadPlan() => Run(_scheduler.ReloadPlanCommand);

    /// <summary>Chạy lệnh và chờ luồng giao diện xử lý xong kết quả</summary>
    private static void Run(ReactiveCommand<Unit, Unit> command)
    {
        command.Execute().Catch(Observable.Return(Unit.Default)).Timeout(TimeSpan.FromSeconds(5)).Wait();
        SpinWait.SpinUntil(() => !command.IsExecuting.FirstAsync().Wait(), TimeSpan.FromSeconds(5));
        OnUi(() => { });
        OnUi(() => { });
    }

    private void ConfirmReturns(bool result) =>
        _dialog.ShowModal<ConfirmDialogViewModel, bool>(Arg.Any<ConfirmDialogViewModel>(), in Arg.Any<DialogOptions>())
            .Returns(result);

    private void PlanRefreshReturns(OperationResult result) =>
        _registration.RefreshPlannedCourseAsync(Arg.Any<CancellationToken>()).Returns(result);

    private void CatalogReturns(Exception? failure, params string[] codes) =>
        _catalog.FetchCoursesBatchAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<int?>(), Arg.Any<int?>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ => Stream(failure, codes));

    private static async IAsyncEnumerable<Course> Stream(Exception? failure, string[] codes)
    {
        await Task.Yield();
        foreach (var code in codes)
        {
            yield return new Course(code, code, 3, 30, 0,
            [
                new CourseSection(false, 1, code, "01", "GV", "", 40, 10, []),
                new CourseSection(false, 2, code, "02", "GV", "", 40, 10, [])
            ]);
        }

        if (failure is not null) throw failure;
    }

    private static async IAsyncEnumerable<Course> WaitForever(
        TaskCompletionSource cancelled, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        finally
        {
            cancelled.TrySetResult();
        }

        yield break;
    }

    private static PlannedCourse Planned(string code) => new(code, code, 3, null, null, null, null, false);

    private static void WaitUntil(Func<bool> condition) =>
        SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(5)).Should().BeTrue();
}
