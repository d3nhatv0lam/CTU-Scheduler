using System;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;

/// <summary>Màn xếp lịch và trang phụ "Thêm môn", dùng chung một danh sách môn.</summary>
public partial class SchedulingWizardViewModel : ViewModelBase,
    IRoutableViewModel,
    IDisposable,
    IActivatableViewModel,
    IHaveCloseInteraction<Unit>
{
    private readonly CompositeDisposable _disposables = new();
    private readonly INavigationRegionManager _navigationRegionManager;
    private readonly IUserInteractionService _userInteractionService;
    private readonly ILogger<SchedulingWizardViewModel> _logger;
    private readonly TimetableSchedulerViewModel _scheduler;
    private readonly FindCourseViewModel _findCourse;
    private bool _hasStartedLoading;

    /// <summary>Trang đang hiện, null khi đang tải hoặc tải lỗi</summary>
    [ObservableAsProperty] private IWizardStep? _currentWizardStep;
    [ObservableAsProperty] private string _btnNextContent = "Xong";

    /// <summary>Đang ở trang thêm môn, không phải màn xếp lịch</summary>
    [Reactive] private bool _isAddingCourses;

    [Reactive] private bool _hasLoadFailed;
    [Reactive] private bool _isReady;

    public string UrlPathSegment => nameof(SchedulingWizardViewModel);
    public IScreen HostScreen { get; }
    public SchedulingWizardContext Context { get; }
    public bool HasUnsavedChanges => _scheduler.HasUnsavedChanges;
    public IObservable<bool> IsLoading => LoadCommand.IsExecuting;
    public ReactiveCommand<Unit, Unit> NavigateNextCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateBackCommand { get; }
    public ReactiveCommand<Unit, Unit> LoadCommand { get; }

    /// <summary>Không tải được kế hoạch thì vẫn có thể tự tìm môn để xếp</summary>
    public ReactiveCommand<Unit, Unit> AddManuallyCommand { get; }
    public Interaction<Unit, Unit> CloseInteraction { get; } = new();
    public ViewModelActivator Activator { get; } = new();

    public SchedulingWizardViewModel(IScreen hostScreen,
        IViewModelFactory viewModelFactory,
        PlannedCourseLoader courseLoader,
        INavigationRegionManager regionManager,
        IUserInteractionService userInteractionService,
        ILogger<SchedulingWizardViewModel> logger)
    {
        HostScreen = hostScreen;
        _navigationRegionManager = regionManager;
        _userInteractionService = userInteractionService;
        _logger = logger;

        Context = new SchedulingWizardContext()
            .DisposeWith(_disposables);
        _findCourse = viewModelFactory.Create<FindCourseViewModel, SchedulingWizardContext>(Context)
            .DisposeWith(_disposables);
        _scheduler = viewModelFactory.Create<TimetableSchedulerViewModel, SchedulingWizardContext>(Context)
            .DisposeWith(_disposables);

        LoadCommand = ReactiveCommand.CreateFromTask(() =>
            {
                HasLoadFailed = false;
                return Context.RunUntilClosedAsync(ct => courseLoader.LoadAsync(Context, ct));
            })
            .DisposeWith(_disposables);

        LoadCommand
            .Subscribe(_ => IsReady = true)
            .DisposeWith(_disposables);

        LoadCommand.Merge(_scheduler.RetryMissingCoursesCommand).Merge(_scheduler.ReloadPlanCommand)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => ShowLoadWarnings())
            .DisposeWith(_disposables);

        LoadCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(ex =>
            {
                _logger.LogError(ex, "Failed to load planned courses");
                HasLoadFailed = true;
            })
            .DisposeWith(_disposables);

        LoadCommand.ThrownExceptions
            .Merge(_scheduler.RetryMissingCoursesCommand.ThrownExceptions)
            .Merge(_scheduler.ReloadPlanCommand.ThrownExceptions)
            .Where(ex => ex is BatchFetchAbortedException { Kind: OperationFailureReason.Unauthorized })
            .Take(1)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SelectMany(_ => Observable.FromAsync(ReturnToLoginAsync))
            .Subscribe()
            .DisposeWith(_disposables);

        _currentWizardStepHelper = this.WhenAnyValue(x => x.IsReady, x => x.IsAddingCourses,
                (isReady, isAdding) => !isReady ? null : isAdding ? (IWizardStep)_findCourse : _scheduler)
            .ToProperty(this, nameof(CurrentWizardStep))
            .DisposeWith(_disposables);

        _btnNextContentHelper = this.WhenAnyValue(x => x.IsAddingCourses)
            .Select(isAdding => isAdding
                ? Observable.Return("Xong")
                : _scheduler.WhenAnyValue(x => x.PaginationTimeTableViewModel.SelectedItemCount)
                    .Select(count => count > 0 ? $"Lưu {count} lịch" : "Chọn lịch để lưu"))
            .Switch()
            .ToProperty(this, nameof(BtnNextContent), scheduler: RxSchedulers.MainThreadScheduler,
                initialValue: "Xong")
            .DisposeWith(_disposables);

        // Quay về màn xếp lịch thì mới xếp lại
        this.WhenAnyValue(x => x.IsAddingCourses)
            .Subscribe(isAdding => _scheduler.IsAddingCourses = isAdding)
            .DisposeWith(_disposables);

        _scheduler.AddCourseCommand
            .Subscribe(_ => IsAddingCourses = true)
            .DisposeWith(_disposables);

        AddManuallyCommand = ReactiveCommand.Create(() =>
            {
                HasLoadFailed = false;
                IsAddingCourses = true;
                IsReady = true;
            })
            .DisposeWith(_disposables);

        NavigateBackCommand = ReactiveCommand.Create(() => { IsAddingCourses = false; })
            .DisposeWith(_disposables);

        var canNavigateNext = this.WhenAnyValue(x => x.CurrentWizardStep)
            .Select(step => step?.CanNavigateNext ?? Observable.Return(false))
            .Switch()
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        NavigateNextCommand = ReactiveCommand.CreateFromTask(NavigateNextAsync, canNavigateNext)
            .DisposeWith(_disposables);

        this.WhenActivated((CompositeDisposable _) =>
        {
            if (_hasStartedLoading) return;
            _hasStartedLoading = true;
            LoadCommand.Execute().Subscribe(_ => { }, _ => { });
        });
    }

    private async Task ReturnToLoginAsync()
    {
        _userInteractionService.Toast.Light.Error("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
        await CloseInteraction.Handle(Unit.Default);
        await _navigationRegionManager.NavigateAndResetTo<LoginViewModel>(RegionIds.Root);
    }

    private async Task NavigateNextAsync()
    {
        if (IsAddingCourses)
        {
            IsAddingCourses = false;
            return;
        }

        _scheduler.Commit();
        await CloseInteraction.Handle(Unit.Default);
        _userInteractionService.Toast.Light.Success("Lưu thời khóa biểu thành công!");
    }

    private void ShowLoadWarnings()
    {
        foreach (var warning in Context.LoadWarnings)
        {
            _userInteractionService.Toast.Light.Warning(warning);
        }

        Context.ClearLoadWarnings();
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _logger.LogDebug("{ViewModel}: Disposed", nameof(SchedulingWizardViewModel));
    }
}
