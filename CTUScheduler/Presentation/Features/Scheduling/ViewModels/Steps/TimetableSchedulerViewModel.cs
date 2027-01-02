using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.ScheduleService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Algorithms.Pruning;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Timetable;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Features.Pagination.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Shared.Models;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using DynamicData;
using DynamicData.Binding;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.SourceGenerators;


namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;

public partial class TimetableSchedulerViewModel : ViewModelBase, IWizardStep, IDisposable,
    IFinishableStep,
    INeedArgs<SchedulingWizardContext>
{
    private readonly CompositeDisposable _disposables = new();
    private readonly ILogger<TimetableSchedulerViewModel> _logger;
    private readonly IScheduleRegistrationService _scheduleRegistrationService;
    private readonly ITimetableGeneratorService _timetableGeneratorService;
    private readonly IUserSessionService _userSessionService;
    private readonly ICtuSessionAccessor _ctuSessionAccessor;

    [Reactive] private SchedulingPreset? _selectedPreset;
    [ObservableAsProperty] private bool _hasNoResults;
    private bool _hasGeneratedAtLeastOnce;

    public IReadOnlyList<SchedulingPreset> Presets { get; } = SchedulingPresetViewModel.DefaultPresets;
    public SchedulingCourseCoordinatorViewModel SchedulingCourseCoordinatorVM { get; }
    public TimetablePaginationViewModel PaginationTimeTableViewModel { get; }
    public AvoidanceFilterViewModel AvoidanceFilterVM { get; }


    public IObservable<bool> CanNavigateNext { get; }
    public ReactiveCommand<Unit, TimetableGenerationResult> GenerateTimeTableCommand { get; }
    public ReactiveCommand<Unit, Unit> CancelGenerationCommand { get; }
    public ReactiveCommand<SchedulingCourseViewModel, Unit> RemoveCourseCommand { get; }
    public ReactiveCommand<SelectableTimetableLayout, Unit> ShowTimetableDetailsCommand { get; }

    public TimetableSchedulerViewModel(SchedulingWizardContext context,
        IScheduleRegistrationService scheduleRegistrationService,
        ITimetableGeneratorService timetableGeneratorService,
        IUserSessionService userSessionService,
        ICtuSessionAccessor ctuSessionAccessor,
        IUserInteractionService userInteractionService,
        IProfileQueryService profileQueryService,
        IViewModelFactory viewModelFactory,
        ILoggerFactory loggerFactory)
    {
        _scheduleRegistrationService = scheduleRegistrationService;
        _timetableGeneratorService = timetableGeneratorService;
        _userSessionService = userSessionService;
        _ctuSessionAccessor = ctuSessionAccessor;
        _logger = loggerFactory.CreateLogger<TimetableSchedulerViewModel>();

        var courseStream = context.CourseBlueprints.Connect()
            .ObserveOn(RxSchedulers.TaskpoolScheduler)
            .Transform(blueprint =>
                new SchedulingCourseViewModel(blueprint, loggerFactory.CreateLogger<SchedulingCourseViewModel>()))
            .DisposeMany()
            .AsObservableList()
            .DisposeWith(_disposables);

        SchedulingCourseCoordinatorVM = new SchedulingCourseCoordinatorViewModel(courseStream,
                loggerFactory.CreateLogger<SchedulingCourseCoordinatorViewModel>())
            .DisposeWith(_disposables);

        RemoveCourseCommand = ReactiveCommand.Create<SchedulingCourseViewModel>(course =>
            {
                context.CourseBlueprints.Remove(course.Blueprint);
            })
            .DisposeWith(_disposables);

        _selectedPreset = Presets[0];
        AvoidanceFilterVM = new AvoidanceFilterViewModel().DisposeWith(_disposables);

        var maxCanSelect = profileQueryService.ProfileUsageState
            .Select(x => x.Limit - x.Current)
            .DistinctUntilChanged();
        
        PaginationTimeTableViewModel = new TimetablePaginationViewModel(
                maxCanSelect,
                new PaginationOptions<SelectableTimetableLayout>
                {
                    PageSize = 12,
                    SortObservable =
                        Observable.Return(
                            SortExpressionComparer<SelectableTimetableLayout>.Descending(x => x.Item.TotalScore))
                })
            .DisposeWith(_disposables);

        CanNavigateNext = PaginationTimeTableViewModel.SelectedItemCountChanged
            .Select(count => count > 0);

        GenerateTimeTableCommand = ReactiveCommand.CreateFromObservable(() =>
                Observable.Using(
                    () => new CancellationDisposable(),
                    stopSource =>
                    {
                        _hasGeneratedAtLeastOnce = true;
                        var courseSectionFlatten =
                            CourseSectionsTrackerFlatten(SchedulingCourseCoordinatorVM.GetGroupedCourses());
                        var scorers = SelectedPreset?.Profile.Scorers;

                        var avoidanceSlots = AvoidanceFilterVM.GetActiveAvoidanceSlots();
                        List<IPruningRule> pruningRules = [];
                        if (avoidanceSlots.Count > 0)
                        {
                            pruningRules.Add(new AvoidTimePruningRule(avoidanceSlots));
                        }

                        int? maxCredits = ResolveMaxCredits();
                        if (maxCredits.HasValue)
                        {
                            pruningRules.Add(new MaxCreditsPruningRule(maxCredits.Value));
                        }

                        var options = new ScheduleGenerationOptions()
                        {
                            CancellationToken = stopSource.Token,
                            MaxResults = 1000,
                            Scorers = scorers ?? [],
                            AdditionalPruningRules = pruningRules
                        };


                        // Bấm dừng chỉ báo cho thuật toán, kết quả đã tìm được vẫn trả về theo luồng bình thường
                        return Observable.Using(
                            () => CancelGenerationCommand!.Subscribe(_ => stopSource.Dispose()),
                            _ => _timetableGeneratorService.Generate(courseSectionFlatten, options)
                                .SubscribeOn(RxSchedulers.TaskpoolScheduler));
                    }))
            .DisposeWith(_disposables);

        // Phải tạo sau GenerateTimeTableCommand, nếu không nút dừng sẽ luôn bị khóa
        CancelGenerationCommand = ReactiveCommand.Create(
                () => _logger.LogInformation("Timetable generation stopped by user."),
                GenerateTimeTableCommand.IsExecuting)
            .DisposeWith(_disposables);

        _hasNoResultsHelper = GenerateTimeTableCommand
            .Select(x => x.Timetables.Count == 0 && !x.IsPartial)
            .ToProperty(this, nameof(HasNoResults), scheduler: RxSchedulers.MainThreadScheduler, initialValue: false)
            .DisposeWith(_disposables);

        GenerateTimeTableCommand
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(result =>
            {
                if (result.IsPartial)
                {
                    userInteractionService.Toast.Light.Warning(result.Timetables.Count > 0
                        ? "Chưa duyệt hết các phương án, có thể còn lịch tốt hơn."
                        : "Đã dừng khi chưa tìm được lịch nào. Thử bớt nhóm hoặc tạo lại.");

                    if (result.Timetables.Count == 0) return;
                }

                PaginationTimeTableViewModel.Clear();

                var timetableLayout =
                    result.Timetables.Select(x =>
                    {
                        var layout =
                            viewModelFactory.Create<TimetablePreviewViewModel, IReadOnlyList<SectionChoice>>(x.Choices);
                        layout.TotalScore = x.Score;

                        return new SelectableTimetableLayout(layout);
                    });

                PaginationTimeTableViewModel.AddRange(timetableLayout);
            })
            .DisposeWith(_disposables);

        // Tự động tạo lại lịch theo tiêu chí mới nếu trước đó đã từng tạo lịch
        this.WhenAnyValue(x => x.SelectedPreset)
            .Skip(1)
            .WhereNotNull()
            .Where(_ => _hasGeneratedAtLeastOnce)
            .Throttle(TimeSpan.FromMilliseconds(300))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(_ => Unit.Default)
            .InvokeCommand(GenerateTimeTableCommand)
            .DisposeWith(_disposables);

        // Tự động tạo lại lịch khi bộ lọc tránh ngày/buổi thay đổi và đóng Flyout
        AvoidanceFilterVM.FilterCommitted
            .Where(_ => _hasGeneratedAtLeastOnce)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .InvokeCommand(GenerateTimeTableCommand)
            .DisposeWith(_disposables);

        ShowTimetableDetailsCommand = ReactiveCommand.CreateFromTask<SelectableTimetableLayout>(async
                selectableTimetableLayout =>
            {
                var options = new DialogOptions
                {
                    SizeMode = DialogSizeMode.Responsive,
                    IsCloseButtonVisible = false,
                    CanLightDismiss = true,
                    HostId = DialogIds.Root
                };
                await userInteractionService.Dialog.ShowModal<TimetableLayoutBaseViewModel, Unit>(
                    selectableTimetableLayout.Item, options);
            })
            .DisposeWith(_disposables);
    }


    private int? ResolveMaxCredits()
    {
        if (_userSessionService.CurrentContext?.MaxCreditPerSemester is { } ctxLimit and > 0)
            return ctxLimit;

        if (_ctuSessionAccessor.Current?.Profile is { } profile)
        {
            const int summerSemester = 3; // hk hè
            var limit = profile.CurrentSemester == summerSemester 
                ? profile.MaxCreditsSummerSemester
                : profile.MaxCreditsMainSemester;

            if (limit > 0) return limit;
        }

        return null;
    }

    private IReadOnlyList<IReadOnlyList<SectionChoice>> CourseSectionsTrackerFlatten(
        IReadOnlyList<IReadOnlyList<Course>> courseSets)
    {
        return courseSets
            .Select(group => group
                .SelectMany(course => course.Sections.Select(section => new SectionChoice(course, section)))
                .ToList()
            ).ToList();
    }

    public void Commit()
    {
        var blueprints = PaginationTimeTableViewModel.GetSelectedItems()
            .Select(x => x.Item.ToScheduleBlueprint());
        _scheduleRegistrationService.RegisterBlueprint(blueprints);
        PaginationTimeTableViewModel.Clear();
    }


    public void Dispose()
    {
        _disposables.Dispose();
        _logger.LogDebug("Disposed");
    }
}