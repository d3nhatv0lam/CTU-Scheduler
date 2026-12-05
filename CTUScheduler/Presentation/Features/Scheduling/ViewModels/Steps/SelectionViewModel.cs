using System;
using System.Collections.Generic;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;

public partial class SelectionViewModel : ViewModelBase, IRoutableViewModel, IDisposable, IHaveCloseInteraction<Unit>
{
    private const string NoRegisteredCoursesBadge = "Chưa có môn đã đăng ký";

    private readonly CompositeDisposable _disposables = new();
    private readonly INavigationRegionManager _navigationRegionManager;
    private readonly ICourseRegistrationService _courseRegistrationService;
    private readonly IUserInteractionService _userInteractionService;

    [ObservableAsProperty] private int _registeredCoursesCount;
    [ObservableAsProperty] private int _totalPlannedCoursesCount;
    [ObservableAsProperty] private bool _hasRegisteredCourses;
    [ObservableAsProperty] private string _keepRegisteredBadgeText = NoRegisteredCoursesBadge;

    public string UrlPathSegment => nameof(SelectionViewModel);
    public IScreen HostScreen { get; }
    public Interaction<Unit, Unit> CloseInteraction { get; } = new();

    public ReactiveCommand<Unit, Unit> ManualSelectionCommand { get; }
    public ReactiveCommand<Unit, Unit> QuickSelectionCommand { get; }
    public ReactiveCommand<Unit, Unit> KeepRegisteredSelectionCommand { get; }
    public ReactiveCommand<Unit, OperationResult> RefreshPlannedCoursesCommand { get; }

    public SelectionViewModel(
        IScreen hostScreen,
        INavigationRegionManager navigationRegionManager,
        ManualSchedulingStrategy manualStrategy,
        QuickSchedulingStrategy quickStrategy,
        KeepRegisteredSchedulingStrategy keepRegisteredStrategy,
        IPlannedCourseStore plannedCourseStore,
        ICourseRegistrationService courseRegistrationService,
        IUserInteractionService userInteractionService)
    {
        HostScreen = hostScreen;
        _navigationRegionManager = navigationRegionManager;
        _courseRegistrationService = courseRegistrationService;
        _userInteractionService = userInteractionService;

        var courseCounts = plannedCourseStore.Changed
            .Select(SummarizeEligibleCourses)
            .Replay(1)
            .RefCount();

        _registeredCoursesCountHelper = courseCounts
            .Select(counts => counts.Registered)
            .ToProperty(this, nameof(RegisteredCoursesCount), scheduler: RxSchedulers.MainThreadScheduler)
            .DisposeWith(_disposables);

        _totalPlannedCoursesCountHelper = courseCounts
            .Select(counts => counts.Total)
            .ToProperty(this, nameof(TotalPlannedCoursesCount), scheduler: RxSchedulers.MainThreadScheduler)
            .DisposeWith(_disposables);

        _hasRegisteredCoursesHelper = this.WhenAnyValue(x => x.RegisteredCoursesCount)
            .Select(count => count > 0)
            .ToProperty(this, nameof(HasRegisteredCourses))
            .DisposeWith(_disposables);

        _keepRegisteredBadgeTextHelper = this.WhenAnyValue(
                x => x.RegisteredCoursesCount,
                x => x.TotalPlannedCoursesCount,
                FormatKeepRegisteredBadge)
            .ToProperty(this, nameof(KeepRegisteredBadgeText), initialValue: NoRegisteredCoursesBadge)
            .DisposeWith(_disposables);

        ManualSelectionCommand = ReactiveCommand.Create(() => NavigateToSelection(manualStrategy))
            .DisposeWith(_disposables);

        QuickSelectionCommand = ReactiveCommand.Create(() => NavigateToSelection(quickStrategy))
            .DisposeWith(_disposables);

        var canUseKeepRegistered = this.WhenAnyValue(x => x.HasRegisteredCourses);
        KeepRegisteredSelectionCommand = ReactiveCommand
            .Create(() => NavigateToSelection(keepRegisteredStrategy), canUseKeepRegistered)
            .DisposeWith(_disposables);

        RefreshPlannedCoursesCommand = ReactiveCommand
            .CreateFromTask(RefreshPlannedCoursesAsync)
            .DisposeWith(_disposables);
    }

    private void NavigateToSelection(SchedulingStrategy strategy)
    {
        _navigationRegionManager.NavigateTo<SchedulingWizardViewModel>(RegionIds.Scheduling, strategy);
    }

    private async Task<OperationResult> RefreshPlannedCoursesAsync(CancellationToken cancellationToken)
    {
        var result = await _courseRegistrationService.RefreshPlannedCourseAsync(cancellationToken);
        await HandleRefreshResultAsync(result);
        return result;
    }

    private async Task HandleRefreshResultAsync(OperationResult result)
    {
        if (result.IsSuccess)
        {
            _userInteractionService.Toast.Light.Success("Đã cập nhật dữ liệu học phần từ HTQL.");
            return;
        }

        if (result.Kind == OperationFailureReason.UserAction)
        {
            return;
        }

        var errorMessage = result.FirstErrorMessage ?? "Không thể cập nhật dữ liệu từ HTQL.";
        _userInteractionService.Toast.Light.Error(errorMessage);

        if (result.Kind == OperationFailureReason.Unauthorized)
        {
            await CloseInteraction.Handle(Unit.Default);
            await _navigationRegionManager.NavigateAndResetTo<LoginViewModel>(RegionIds.Root);
        }
    }

    private static (int Registered, int Total) SummarizeEligibleCourses(IReadOnlyList<PlannedCourse>? plannedCourses)
    {
        if (plannedCourses is null || plannedCourses.Count == 0)
        {
            return (0, 0);
        }

        var deduped = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var course in plannedCourses)
        {
            if (string.IsNullOrWhiteSpace(course.Code) ||
                PlannedCourseSectionMatcher.IsAdvisoryCourse(course.Code))
            {
                continue;
            }

            var key = course.Code.Trim();
            if (!deduped.TryGetValue(key, out var existingRegistered) || (!existingRegistered && course.IsRegistered))
            {
                deduped[key] = course.IsRegistered;
            }
        }

        var registeredCount = 0;
        foreach (var isRegistered in deduped.Values)
        {
            if (isRegistered)
            {
                registeredCount++;
            }
        }

        return (registeredCount, deduped.Count);
    }

    private static string FormatKeepRegisteredBadge(int registeredCount, int totalCount)
    {
        return registeredCount > 0
            ? $"Giữ {registeredCount}/{totalCount} môn đã đăng ký"
            : NoRegisteredCoursesBadge;
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
