using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.ScheduleService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Algorithms;
using CTUScheduler.Core.Algorithms.Pruning;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;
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
using CTUScheduler.Presentation.Services.UserInteractionService.Extensions;
using CTUScheduler.Presentation.Shared.Models;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using DynamicData;
using DynamicData.Binding;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.SourceGenerators;


namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;

public partial class TimetableSchedulerViewModel : ViewModelBase, IWizardStep, IDisposable,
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
    private readonly BehaviorSubject<IComparer<SelectableTimetableLayout>> _timetableOrder = new(TimetableOrder);
    private readonly Subject<Unit> _generationSuperseded = new();
    private string _lastScheduledCourses = string.Empty;
    private Func<(string Message, string? CourseCode)> _explainNoResults = () => (string.Empty, null);

    /// <summary>Lý do không có lịch nào để hiện, trống nếu có lịch</summary>
    [Reactive] private string _noResultsMessage = string.Empty;

    /// <summary>Môn nên sửa nhóm trước tiên khi không có lịch</summary>
    [Reactive] private SchedulingCourseViewModel? _noResultsCourse;

    /// <summary>Lưu ý về kết quả đang hiện, trống nếu không có gì cần nói</summary>
    [Reactive] private string _statusMessage = string.Empty;

    /// <summary>Đang mở bảng sửa môn, chờ sửa xong mới xếp lại</summary>
    [Reactive] private bool _isEditingCourses;

    /// <summary>Đang ở trang thêm môn, chờ quay lại mới xếp</summary>
    [Reactive] private bool _isAddingCourses;

    [ObservableAsProperty] private string _coursesSummary = string.Empty;

    /// <summary>Có nhóm hết chỗ đang không được xếp</summary>
    [ObservableAsProperty] private bool _hasSkippedFullSections;

    /// <summary>Nêu mã các môn chưa tải được, trống nếu đủ môn</summary>
    [ObservableAsProperty] private string _missingCoursesMessage = string.Empty;

    /// <summary>Lượt xếp đã chạy đủ lâu để cần báo tiến độ, xếp xong ngay thì không nháy thanh load</summary>
    [ObservableAsProperty] private bool _isGeneratingSlowly;

    private static IComparer<SelectableTimetableLayout> TimetableOrder =>
        SortExpressionComparer<SelectableTimetableLayout>
            .Descending(x => x.IsKept)
            .ThenByDescending(x => x.Item.TotalScore);

    public IReadOnlyList<SchedulingPreset> Presets { get; } = SchedulingPresetViewModel.DefaultPresets;
    public SchedulingCourseCoordinatorViewModel SchedulingCourseCoordinatorVM { get; }
    public TimetablePaginationViewModel PaginationTimeTableViewModel { get; }
    public AvoidanceFilterViewModel AvoidanceFilterVM { get; }
    public SchedulingWizardContext Context { get; }

    /// <summary>Đóng lúc này sẽ mất lịch đã chọn hoặc các thay đổi về môn</summary>
    public bool HasUnsavedChanges =>
        PaginationTimeTableViewModel.SelectedItemCount > 0 || HasCourseEdits;

    private bool HasCourseEdits =>
        Context.HasCourseEdits || SchedulingCourseCoordinatorVM.SchedulingCourses.Any(x => !x.IsMainCourse);


    public IObservable<bool> CanNavigateNext { get; }
    public ReactiveCommand<Unit, TimetableGenerationResult> GenerateTimeTableCommand { get; }
    public ReactiveCommand<Unit, Unit> CancelGenerationCommand { get; }
    public ReactiveCommand<SchedulingCourseViewModel, Unit> RemoveCourseCommand { get; }
    public ReactiveCommand<Unit, Unit> AddCourseCommand { get; }
    public ReactiveCommand<Unit, Unit> RetryMissingCoursesCommand { get; }
    public ReactiveCommand<Unit, Unit> ReloadPlanCommand { get; }
    public ReactiveCommand<Unit, Unit> IncludeFullSectionsCommand { get; }
    public ReactiveCommand<SelectableTimetableLayout, Unit> ShowTimetableDetailsCommand { get; }

    public TimetableSchedulerViewModel(SchedulingWizardContext context,
        IScheduleRegistrationService scheduleRegistrationService,
        ITimetableGeneratorService timetableGeneratorService,
        IUserSessionService userSessionService,
        ICtuSessionAccessor ctuSessionAccessor,
        IUserInteractionService userInteractionService,
        IProfileQueryService profileQueryService,
        IViewModelFactory viewModelFactory,
        PlannedCourseLoader plannedCourseLoader,
        ILoggerFactory loggerFactory)
    {
        Context = context;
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

        // Màn hình chứa sẽ mở trang thêm môn
        AddCourseCommand = ReactiveCommand.Create(() => { }).DisposeWith(_disposables);

        IncludeFullSectionsCommand = ReactiveCommand.Create(() =>
            {
                foreach (var course in SchedulingCourseCoordinatorVM.SchedulingCourses
                             .Where(x => x.SkippedFullSectionCount > 0))
                {
                    foreach (var section in course.Sections.Where(x => x.IsFull)) section.IsSelected = true;
                }
            })
            .DisposeWith(_disposables);

        RetryMissingCoursesCommand = ReactiveCommand.CreateFromTask(() =>
                context.RunUntilClosedAsync(ct => plannedCourseLoader.RetryMissingAsync(context, ct)))
            .DisposeWith(_disposables);

        ReloadPlanCommand = ReactiveCommand.CreateFromTask(() => context.RunUntilClosedAsync(async ct =>
            {
                if (HasCourseEdits && !await userInteractionService.Dialog.ConfirmAsync(
                        "Tải lại kế hoạch học tập",
                        "Các thay đổi về môn và nhóm sẽ trở về mặc định. Môn bạn tự thêm vẫn được giữ.",
                        "Tải lại", "Không"))
                {
                    return;
                }

                await plannedCourseLoader.ReloadAsync(context, ct);
                if (context.MissingCourseCodes.Count == 0)
                    userInteractionService.Toast.Light.Success("Đã cập nhật kế hoạch học tập.");
            }))
            .DisposeWith(_disposables);

        // Hết phiên thì màn hình chứa sẽ đưa về đăng nhập, người dùng tự hủy thì không cần báo
        RetryMissingCoursesCommand.ThrownExceptions.Merge(ReloadPlanCommand.ThrownExceptions)
            .Where(ex => ex is not BatchFetchAbortedException
            {
                Kind: OperationFailureReason.Unauthorized or OperationFailureReason.UserAction
            })
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(ex =>
            {
                _logger.LogWarning(ex, "Failed to reload courses");
                userInteractionService.Toast.Light.Error(ex is BatchFetchAbortedException
                    ? ex.Message
                    : "Chưa tải lại được môn học. Vui lòng thử lại.");
            })
            .DisposeWith(_disposables);

        _coursesSummaryHelper = SchedulingCourseCoordinatorVM.CoursesChanged
            .Merge(context.WhenAnyValue(x => x.MissingCourseCodes).Select(_ => Unit.Default))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(_ => DescribeCourses())
            .ToProperty(this, nameof(CoursesSummary), initialValue: string.Empty)
            .DisposeWith(_disposables);

        _hasSkippedFullSectionsHelper = SchedulingCourseCoordinatorVM.CoursesChanged
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(_ => SchedulingCourseCoordinatorVM.SchedulingCourses.Any(x => x.SkippedFullSectionCount > 0))
            .ToProperty(this, nameof(HasSkippedFullSections))
            .DisposeWith(_disposables);

        _missingCoursesMessageHelper = context.WhenAnyValue(x => x.MissingCourseCodes)
            .Select(codes => codes.Count > 0 ? $"Chưa tải được {string.Join(", ", codes)}" : string.Empty)
            .ToProperty(this, nameof(MissingCoursesMessage), scheduler: RxSchedulers.MainThreadScheduler,
                initialValue: string.Empty)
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
                    SortObservable = _timetableOrder
                })
            .DisposeWith(_disposables);

        CanNavigateNext = PaginationTimeTableViewModel.SelectedItemCountChanged
            .Select(count => count > 0);

        GenerateTimeTableCommand = ReactiveCommand.CreateFromObservable(() =>
                Observable.Using(
                    () => new CancellationDisposable(),
                    stopSource =>
                    {
                        StatusMessage = string.Empty;
                        var groupedCourses = SchedulingCourseCoordinatorVM.GetGroupedCourses();
                        _lastScheduledCourses = GetCoursesKey(groupedCourses);
                        var courseSectionFlatten = CourseSectionsTrackerFlatten(groupedCourses);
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

                        _explainNoResults = () =>
                        {
                            var reason = NoTimetableExplainer.Explain(courseSectionFlatten, maxCredits, avoidanceSlots);
                            return (DescribeNoTimetable(reason, maxCredits), reason.Courses.LastOrDefault()?.Code);
                        };

                        var options = new ScheduleGenerationOptions()
                        {
                            CancellationToken = stopSource.Token,
                            // Thuật toán luôn giữ các lịch điểm cao nhất, 20 trang là quá đủ để chọn
                            MaxResults = 240,
                            Scorers = scorers ?? [],
                            AdditionalPruningRules = pruningRules
                        };


                        // Bấm dừng chỉ báo cho thuật toán, kết quả đã tìm được vẫn trả về theo luồng bình thường
                        return Observable.Using(
                            () => CancelGenerationCommand!.Subscribe(_ => stopSource.Dispose()),
                            _ => _timetableGeneratorService.Generate(courseSectionFlatten, options)
                                .SubscribeOn(RxSchedulers.TaskpoolScheduler));
                    })
                    .TakeUntil(_generationSuperseded))
            .DisposeWith(_disposables);

        // Phải tạo sau GenerateTimeTableCommand, nếu không nút dừng sẽ luôn bị khóa
        CancelGenerationCommand = ReactiveCommand.Create(
                () => _logger.LogInformation("Timetable generation stopped by user."),
                GenerateTimeTableCommand.IsExecuting)
            .DisposeWith(_disposables);

        _isGeneratingSlowlyHelper = GenerateTimeTableCommand.IsExecuting
            .Select(isExecuting => isExecuting
                ? Observable.Timer(TimeSpan.FromMilliseconds(300)).Select(_ => true)
                : Observable.Return(false))
            .Switch()
            .ToProperty(this, nameof(IsGeneratingSlowly), scheduler: RxSchedulers.MainThreadScheduler)
            .DisposeWith(_disposables);

        _hasNoResultsHelper = this.WhenAnyValue(x => x.NoResultsMessage)
            .Select(message => message.Length > 0)
            .ToProperty(this, nameof(HasNoResults), scheduler: RxSchedulers.MainThreadScheduler, initialValue: false)
            .DisposeWith(_disposables);

        GenerateTimeTableCommand
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(result =>
            {
                if (result is { IsPartial: true, Timetables.Count: 0 })
                {
                    StatusMessage = "Đã dừng khi chưa tìm được lịch nào. Thử bớt nhóm hoặc xếp lại.";
                    return;
                }

                var kept = PaginationTimeTableViewModel.GetSelectedItems();
                var (reason, courseCode) = result.Timetables.Count == 0 ? _explainNoResults() : (string.Empty, null);
                NoResultsCourse = SchedulingCourseCoordinatorVM.SchedulingCourses
                    .FirstOrDefault(x => x.Item.Code == courseCode);
                // Còn lịch đã chọn thì vẫn phải thấy chúng, lý do chỉ hiện thành một dòng phía trên
                NoResultsMessage = kept.Count == 0 ? reason : string.Empty;
                StatusMessage = result.IsPartial
                    ? "Chưa duyệt hết các phương án, có thể còn lịch tốt hơn."
                    : kept.Count > 0 && reason.Length > 0 ? $"Không có lịch mới. {reason}" : string.Empty;

                var keptKeys = kept.Select(x => GetTimetableKey(x.Item.Choices)).ToHashSet();
                foreach (var item in kept) item.IsKept = true;
                _timetableOrder.OnNext(TimetableOrder);

                var timetableLayout =
                    result.Timetables.Where(x => !keptKeys.Contains(GetTimetableKey(x.Choices))).Select(x =>
                    {
                        var layout =
                            viewModelFactory.Create<TimetablePreviewViewModel, IReadOnlyList<SectionChoice>>(x.Choices);
                        layout.TotalScore = x.Score;

                        return new SelectableTimetableLayout(layout);
                    });

                PaginationTimeTableViewModel.ReplaceUnselected(timetableLayout);
            })
            .DisposeWith(_disposables);

        var presetChanged = this.WhenAnyValue(x => x.SelectedPreset)
            .Skip(1)
            .WhereNotNull()
            .Throttle(TimeSpan.FromMilliseconds(300))
            .Select(_ => Unit.Default);

        var coursesSettled = SchedulingCourseCoordinatorVM.CoursesChanged
            .Throttle(TimeSpan.FromMilliseconds(500));

        var editingFinished = this.WhenAnyValue(x => x.IsEditingCourses, x => x.IsAddingCourses)
            .Skip(1)
            .Select(_ => Unit.Default);

        // Tự xếp lần đầu khi đã nạp môn và xếp lại khi có thay đổi. Lượt đang chạy bị bỏ vì kết quả đã cũ.
        Observable.Merge(
                presetChanged,
                AvoidanceFilterVM.FilterCommitted,
                coursesSettled.Merge(editingFinished)
                    .ObserveOn(RxSchedulers.MainThreadScheduler)
                    .Where(_ => !IsEditingCourses && !IsAddingCourses && HasCourseChanges()))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Where(_ => SchedulingCourseCoordinatorVM.SchedulingCourses.Count > 0 || HasCourseChanges())
            .Subscribe(_ =>
            {
                _generationSuperseded.OnNext(Unit.Default);
                GenerateTimeTableCommand.Execute().Subscribe(_ => { }, _ => { });
            })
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


    private static string DescribeNoTimetable(NoTimetableReason reason, int? maxCredits)
    {
        var names = string.Join(" và ", reason.Courses.Select(x => $"{x.Code} {x.Name_VN}"));
        return reason.Kind switch
        {
            NoTimetableReasonKind.NoCourses => "Chưa có môn nào để xếp.",
            NoTimetableReasonKind.TooManyCredits =>
                $"Các môn đang xếp cần ít nhất {reason.MinimumCredits} tín chỉ, vượt giới hạn {maxCredits} tín chỉ. Hãy bớt môn.",
            NoTimetableReasonKind.BlockedByAvoidance =>
                $"{names} chỉ có nhóm rơi vào buổi bạn muốn tránh. Hãy bỏ bớt buổi tránh hoặc thêm nhóm.",
            NoTimetableReasonKind.AlwaysOverlapping =>
                $"{names} trùng giờ ở mọi nhóm đang chọn. Hãy thêm nhóm hoặc bỏ một trong hai môn.",
            NoTimetableReasonKind.OverlappingAfterAvoidance =>
                $"{names} trùng giờ ở mọi nhóm còn lại sau khi tránh buổi. Hãy bỏ bớt buổi tránh hoặc thêm nhóm.",
            _ => "Các môn đang xếp không khớp giờ với nhau. Hãy thêm nhóm hoặc bớt môn."
        };
    }

    private string DescribeCourses()
    {
        var courses = SchedulingCourseCoordinatorVM.SchedulingCourses;
        var missing = Context.MissingCourseCodes.Count;
        var skipped = courses.Sum(x => x.SkippedFullSectionCount);

        var text = missing > 0 ? $"{courses.Count}/{courses.Count + missing} môn" : $"{courses.Count} môn";
        return skipped > 0 ? $"{text} · bỏ qua {skipped} nhóm hết chỗ" : text;
    }

    private bool HasCourseChanges() =>
        GetCoursesKey(SchedulingCourseCoordinatorVM.GetGroupedCourses()) != _lastScheduledCourses;

    private static string GetCoursesKey(IEnumerable<IReadOnlyList<Course>> groupedCourses) =>
        string.Join(';', groupedCourses.Select(group => string.Join('|', group.Select(
            course => $"{course.Code}:{string.Join(',', course.Sections.Select(x => x.Group))}"))));

    private static string GetTimetableKey(IEnumerable<SectionChoice> choices) =>
        string.Join('|', choices.Select(x => $"{x.Course.Code}:{x.Section.Group}").Order(StringComparer.Ordinal));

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