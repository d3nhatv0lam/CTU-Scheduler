using System;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;

public partial class SchedulingWizardViewModel : ViewModelBase,
    IRoutableViewModel,
    IDisposable,
    IActivatableViewModel,
    IHaveCloseInteraction<Unit>,
    INeedArgs<SchedulingStrategy>
{
    private readonly CompositeDisposable _disposables = new();
    private readonly INavigationRegionManager _navigationRegionManager;
    private readonly IUserInteractionService _userInteractionService;
    private readonly ILogger<SchedulingWizardViewModel> _logger;

    [ObservableAsProperty] private IWizardStep[] _stepsVM = [];
    [ObservableAsProperty] private IWizardStep? _currentWizardStep;
    [ObservableAsProperty] private string _btnNextContent = "Xong";

    /// <summary>Đang ở trang thêm môn, không phải màn xếp lịch</summary>
    [ObservableAsProperty] private bool _isAddingCourses;
    [Reactive] private int _currentStepIndex;

    /// <summary>Trang thêm môn được mở từ màn xếp lịch, nên quay lại sẽ về màn đó</summary>
    [Reactive] private bool _isAddingFromScheduler;

    public string UrlPathSegment => nameof(SchedulingWizardViewModel);
    public IScreen HostScreen { get; }
    public SchedulingWizardContext Context { get; }
    public IObservable<bool> IsLoading => LoadStepsCommand.IsExecuting;
    public ReactiveCommand<Unit, Unit> NavigateNextCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateBackCommand { get; }
    public ReactiveCommand<Unit, IWizardStep[]> LoadStepsCommand { get; }
    public Interaction<Unit, Unit> CloseInteraction { get; } = new();
    public ViewModelActivator Activator { get; } = new();


    public SchedulingWizardViewModel(IScreen hostScreen,
        SchedulingStrategy strategy,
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
        var context = Context;

        // 1. Setup Step Loading Logic
        LoadStepsCommand = ReactiveCommand.CreateFromTask(() =>
            {
                context.ClearLoadWarnings();
                return strategy.CreateStepsAsync(context, _disposables);
            })
            .DisposeWith(_disposables);

        _stepsVMHelper = LoadStepsCommand
            .ToProperty(this, x => x.StepsVM, initialValue: [])
            .DisposeWith(_disposables);

        LoadStepsCommand
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => ShowLoadWarnings(context))
            .DisposeWith(_disposables);

        LoadStepsCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(ex => Observable.FromAsync(() => HandleLoadFailureAsync(ex)))
            .Concat()
            .Subscribe()
            .DisposeWith(_disposables);


        _currentWizardStepHelper = this.WhenAnyValue(x => x.CurrentStepIndex, x => x.StepsVM)
            .Select(tuple =>
            {
                var (stepIndex, stepsVM) = tuple;
                return stepsVM.Length > stepIndex ? stepsVM[stepIndex] : null;
            })
            .ToProperty(this, nameof(CurrentWizardStep))
            .DisposeWith(_disposables);

        _btnNextContentHelper = this.WhenAnyValue(x => x.CurrentWizardStep)
            .Select(step => step is TimetableSchedulerViewModel scheduler
                ? scheduler.WhenAnyValue(x => x.PaginationTimeTableViewModel.SelectedItemCount)
                    .Select(count => count > 0 ? $"Lưu {count} lịch" : "Chọn lịch để lưu")
                : Observable.Return("Xong"))
            .Switch()
            .ToProperty(this, nameof(BtnNextContent), scheduler: RxSchedulers.MainThreadScheduler,
                initialValue: "Xong")
            .DisposeWith(_disposables);

        _isAddingCoursesHelper = this.WhenAnyValue(x => x.CurrentWizardStep)
            .Select(step => step is FindCourseViewModel)
            .ToProperty(this, nameof(IsAddingCourses))
            .DisposeWith(_disposables);


        NavigateBackCommand = ReactiveCommand.Create(NavigateBack)
            .DisposeWith(_disposables);

        var canNavigateNext = this.WhenAnyValue(x => x.CurrentWizardStep)
            .Select(step => step?.CanNavigateNext ?? Observable.Return(false))
            .Switch()
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        NavigateNextCommand = ReactiveCommand.CreateFromTask(NavigateNext, canNavigateNext)
            .DisposeWith(_disposables);

        CurrentStepIndex = strategy.StartStepIndex;

        this.WhenAnyValue(x => x.StepsVM, x => x.CurrentStepIndex)
            .Subscribe(state =>
            {
                foreach (var scheduler in state.Item1.OfType<TimetableSchedulerViewModel>())
                    scheduler.IsAddingCourses = Array.IndexOf(state.Item1, scheduler) != state.Item2;
            })
            .DisposeWith(_disposables);

        this.WhenAnyValue(x => x.StepsVM)
            .Select(steps => steps.OfType<TimetableSchedulerViewModel>().Select(x => x.AddCourseCommand).Merge())
            .Switch()
            .Subscribe(_ =>
            {
                IsAddingFromScheduler = true;
                CurrentStepIndex = 0;
            })
            .DisposeWith(_disposables);

        this.WhenActivated(disposables =>
        {
            if (StepsVM.Length == 0 || context.CourseBlueprints.Count == 0)
            {
                LoadStepsCommand.Execute()
                    .Subscribe()
                    .DisposeWith(disposables);
            }
        });
    }

    private async Task HandleLoadFailureAsync(Exception exception)
    {
        _logger.LogError(exception, "Failed to load scheduling steps");

        if (exception is BatchFetchAbortedException { Kind: OperationFailureReason.Unauthorized })
        {
            _userInteractionService.Toast.Light.Error("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
            await CloseInteraction.Handle(Unit.Default);
            await _navigationRegionManager.NavigateAndResetTo<LoginViewModel>(RegionIds.Root);
            return;
        }

        _userInteractionService.Toast.Light.Error("Không thể tải dữ liệu lập lịch. Vui lòng thử lại!");
    }

    private async Task NavigateNext()
    {
        if (StepsVM.Length == 0) return;

        if (CurrentStepIndex == StepsVM.Length - 1)
        {
            if (CurrentWizardStep is IFinishableStep finishableStep)
                finishableStep.Commit();

            await CloseInteraction.Handle(Unit.Default);
            _userInteractionService.Toast.Light.Success("Lưu thời khóa biểu thành công!");
        }
        else if (CurrentStepIndex < StepsVM.Length - 1)
        {
            IsAddingFromScheduler = false;
            CurrentStepIndex++;
        }
        else
        {
            _logger.LogWarning("{ViewModel}: invalid index step?", nameof(SchedulingWizardViewModel));
        }
    }

    private void NavigateBack()
    {
        if (IsAddingFromScheduler)
        {
            IsAddingFromScheduler = false;
            CurrentStepIndex++;
        }
        else if (CurrentStepIndex <= 0)
        {
            _navigationRegionManager.NavigateAndResetTo<SelectionViewModel>(RegionIds.Scheduling);
        }
        else
            CurrentStepIndex--;
    }

    private void ShowLoadWarnings(SchedulingWizardContext context)
    {
        if (context.LoadWarnings.Count == 0)
        {
            return;
        }

        foreach (var warning in context.LoadWarnings)
        {
            _userInteractionService.Toast.Light.Warning(warning);
        }

        context.ClearLoadWarnings();
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _logger.LogDebug("{ViewModel}: Disposed", nameof(SchedulingWizardViewModel));
    }
}