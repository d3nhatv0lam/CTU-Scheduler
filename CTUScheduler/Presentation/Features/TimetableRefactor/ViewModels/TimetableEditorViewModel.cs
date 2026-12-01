using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using Avalonia.Threading;
using CTUScheduler.AppServices.Services.ScheduleService;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Academic.Curriculum.Schedule;
using CTUScheduler.Core.Models.Settings;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Infrastructure.Excel;
using CTUScheduler.Presentation.Features.TimetableRefactor.Adapters;
using CTUScheduler.Presentation.Features.TimetableRefactor.Models;
using CTUScheduler.Presentation.Services.ControlRenderer;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using DynamicData;
using ReactiveUI;
using DynamicData.Aggregation;

namespace CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;

public class TimetableEditorViewModel : TimetableLayoutBaseViewModel, INeedArgs<ScheduleProfile>
{
    private readonly ScheduleProfile _scheduleProfile;
    private readonly ICourseQueryService _courseQueryService;
    private readonly IObservableList<TimetableRenderItem> _sharedCourse;

    public ScheduleProfile ScheduleProfile => _scheduleProfile;


    public TimetableEditorViewModel(
        ScheduleProfile scheduleProfile,
        ICourseQueryService courseQueryService,
        IExcelExporterService excelExporter,
        IFileExportService fileExportService,
        IControlRendererService controlRendererService,
        ITimetablePreviewRenderer timetablePreviewRenderer,
        IUserInteractionService userInteractionService,
        IThemeService themeService) : base(excelExporter, fileExportService, controlRendererService,
        timetablePreviewRenderer, userInteractionService, themeService)
    {
        ArgumentNullException.ThrowIfNull(scheduleProfile);

        _scheduleProfile = scheduleProfile;
        _courseQueryService = courseQueryService;

        Name = _scheduleProfile.Name;
        LastUpdated = _scheduleProfile.LastUpdated;

        var savedRef = scheduleProfile.SavedCourseGroupKeys;
        _sharedCourse = courseQueryService.ConnectCourses()
            .ObserveOn(RxSchedulers.TaskpoolScheduler)
            .Filter(x => savedRef.ContainsKey(x.Code))
            .MergeMany(runtimeCourse =>
            {
                string targetGroup = savedRef[runtimeCourse.Code];
                return runtimeCourse.Sections.Connect()
                    .Filter(s => string.Equals(s.Group, targetGroup, StringComparison.OrdinalIgnoreCase))
                    .Transform(section =>
                    {
                        var adapter = new LiveCourseAdapter(runtimeCourse, section);
                        return CreateRenderItem(adapter);
                    });
            })
            .DisposeMany()
            .RemoveKey()
            .AsObservableList()
            .DisposeWith(Disposables);

        VisualizerVM = new TimetableViewModel(_sharedCourse)
            .DisposeWith(Disposables);

        _sharedCourse.Connect()
            .Transform(item => item.SharedData)
            .AutoRefresh(shared => shared.Credits)
            .Transform(shared => shared.Credits, transformOnRefresh: true)
            .Sum(credit => credit)
            .Throttle(TimeSpan.FromMilliseconds(50))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(sum => TotalCredits = sum)
            .DisposeWith(Disposables);

        _sharedCourse.CountChanged
            .Throttle(TimeSpan.FromMilliseconds(50))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(count => SubjectsCount = count)
            .DisposeWith(Disposables);

        _sharedCourse.Connect()
            .Transform(item => item.SharedData)
            .AutoRefresh(shared => shared.RemainingStudents)
            .Throttle(TimeSpan.FromMilliseconds(50))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ =>
            {
                var fullItems = _sharedCourse.Items
                    .Where(x => x.SharedData.RemainingStudents <= 0)
                    .ToList();

                if (fullItems.Count > 0)
                {
                    HasFullSections = true;
                    var details = fullItems.Select(x => $"• {x.SharedData.CourseCode} - {x.SharedData.CourseName_VN} (Nhóm {x.SharedData.Group}: {x.SharedData.RemainingStudents}/{x.SharedData.TotalStudents})");
                    FullSectionsWarningText = $"Có {fullItems.Count} lớp học phần đã hết slot:\n{string.Join("\n", details)}";
                }
                else
                {
                    HasFullSections = false;
                    FullSectionsWarningText = null;
                }
            })
            .DisposeWith(Disposables);

        _sharedCourse.Connect()
            .Throttle(TimeSpan.FromSeconds(1))
            .Skip(1)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ =>
            {
                LastUpdated = DateTimeOffset.Now;
                _scheduleProfile.LastUpdated = LastUpdated;
            })
            .DisposeWith(Disposables);

        // Dựng ảnh preview ngay lập tức ngay khi nạp dữ liệu xong
        _sharedCourse.Connect()
            .Take(1)
            .Throttle(TimeSpan.FromMilliseconds(100))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(_ => Observable.FromAsync(GenerateAndApplyPreviewAsync))
            .Switch()
            .Subscribe()
            .DisposeWith(Disposables);

        // Các lần tiếp theo (sửa đổi môn học): Trì hoãn 1 giây (Debounce) để tối ưu hiệu năng khi click liên tục
        _sharedCourse.Connect()
            .Skip(1)
            .Throttle(TimeSpan.FromSeconds(1))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(_ => Observable.FromAsync(async ct =>
            {
                DisposePreviewImages();
                await GenerateAndApplyPreviewAsync(ct);
            }))
            .Switch()
            .Subscribe()
            .DisposeWith(Disposables);

        this.WhenAnyValue(x => x.Name)
            .Skip(1)
            .Subscribe(name =>
            {
                _scheduleProfile.Name = name;
                _scheduleProfile.LastUpdated = DateTimeOffset.Now;
            })
            .DisposeWith(Disposables);
    }

    public override ScheduleBlueprint ToScheduleBlueprint()
    {
        var savedRef = _scheduleProfile.SavedCourseGroupKeys;
        var courses = new List<Course>(savedRef.Count);

        foreach (var (courseCode, group) in savedRef)
        {
            var course = _courseQueryService.GetCourseSnapshot(courseCode);
            if (course is null) continue;

            var filteredSections = course.Sections
                .Where(section => string.Equals(section.Group, group, StringComparison.OrdinalIgnoreCase))
                .ToList();

            courses.Add(course.WithSections(filteredSections));
        }

        return new ScheduleBlueprint(courses, _scheduleProfile);
    }

    protected override void OnThemeChanged(AppTheme newTheme)
    {
        base.OnThemeChanged(newTheme);

        if (!HasCachedPreview(newTheme))
        {
            _ = GenerateAndApplyPreviewAsync(CancellationToken.None);
        }
        
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            foreach (var item in _sharedCourse.Items)
            {
                item.Dispose();
            }

            Debug.WriteLine($"TimetableEditorViewModel ID: {_scheduleProfile.Id}, Name: {Name} has been disposed");
        }

        base.Dispose(isDisposing);
    }
}