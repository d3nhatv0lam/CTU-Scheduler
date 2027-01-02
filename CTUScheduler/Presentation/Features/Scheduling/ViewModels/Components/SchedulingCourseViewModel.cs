using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Shared.Interfaces;
using DynamicData;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;

public partial class SchedulingCourseViewModel : ViewModelBase, INeedArgs<CourseBlueprint>, IDisposable
{
    private readonly CompositeDisposable _disposables = new();
    private readonly ILogger<SchedulingCourseViewModel> _logger;
    [Reactive] private bool _isMainCourse = true;
    [Reactive] private int _mainCourseLockCount = 0;
    [Reactive] private IEnumerable<SchedulingCourseViewModel> _replacementOptions = [];
    [Reactive] private SchedulingCourseViewModel? _selectedReplacement;

    [ObservableAsProperty] private bool _isLocked;

    /// <summary>Một dòng mô tả các nhóm đang xếp và vai trò của môn</summary>
    [ObservableAsProperty] private string _summary = string.Empty;
    private bool _isSyncingSections;

    /// <summary>Môn học chỉ gồm các nhóm đang được xếp</summary>
    [Reactive] private Course _item;

    /// <summary>Số nhóm hết chỗ đang không được xếp</summary>
    [Reactive] private int _skippedFullSectionCount;

    /// <summary>Mọi nhóm đang xếp đều hết chỗ</summary>
    [Reactive] private bool _hasOnlyFullSections;

    public CourseBlueprint Blueprint { get; }
    public IReadOnlyList<SelectableCourseSection> Sections { get; }

    public SchedulingCourseViewModel(CourseBlueprint blueprint, ILogger<SchedulingCourseViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        ArgumentNullException.ThrowIfNull(logger);

        Blueprint = blueprint;
        _item = blueprint.CoreCourse;
        _logger = logger;
        Sections = blueprint.CoreCourse.Sections.Select(x => new SelectableCourseSection(x)).ToList();

        blueprint.SectionsSourceChanges
            .ToCollection()
            .Subscribe(SyncSections)
            .DisposeWith(_disposables);

        foreach (var section in Sections)
        {
            section.WhenAnyValue(x => x.IsSelected)
                .Skip(1)
                .Where(_ => !_isSyncingSections)
                .Subscribe(_ => ToggleSection(section))
                .DisposeWith(_disposables);
        }

        this.WhenAnyValue(x => x.IsMainCourse)
            .Where(isMain => isMain)
            .Subscribe(_ => SelectedReplacement = null)
            .DisposeWith(_disposables);

        _isLockedHelper = this.WhenAnyValue(x => x.MainCourseLockCount)
            .Select(count => count > 0)
            .ToProperty(this, nameof(IsLocked))
            .DisposeWith(_disposables);

        _summaryHelper = this.WhenAnyValue(x => x.Item, x => x.SelectedReplacement, (_, _) => DescribeSections())
            .ToProperty(this, nameof(Summary), initialValue: DescribeSections())
            .DisposeWith(_disposables);

        SchedulingCourseViewModel? oldReplacement = SelectedReplacement;
        this.WhenAnyValue(x => x.SelectedReplacement)
            .Subscribe(newReplacement =>
            {
                if (ReferenceEquals(oldReplacement, newReplacement)) return;

                if (oldReplacement != null)
                    oldReplacement.MainCourseLockCount--;

                if (newReplacement != null)
                    newReplacement.MainCourseLockCount++;

                oldReplacement = newReplacement;
            })
            .DisposeWith(_disposables);
    }

    private string DescribeSections()
    {
        var count = Item.Sections.Count;
        var text = Blueprint.RegisteredGroup is { } group && count == 1 && Item.Sections[0].Group == group
            ? $"Giữ nhóm {group} đã đăng ký, bấm để đổi"
            : count == Sections.Count
                ? $"Xếp cả {count} nhóm"
                : $"Xếp {count}/{Sections.Count} nhóm";

        if (SkippedFullSectionCount > 0) text += $" · {SkippedFullSectionCount} nhóm hết chỗ";
        if (SelectedReplacement is { } main) text += $" · thay cho {main.Item.Code}";
        return text;
    }

    private void SyncSections(IReadOnlyCollection<CourseSection> selected)
    {
        var groups = selected.Select(x => x.Group).ToHashSet();

        _isSyncingSections = true;
        foreach (var section in Sections)
        {
            section.IsSelected = groups.Contains(section.Item.Group);
            // Bỏ nhóm cuối cùng sẽ làm môn biến mất khỏi lịch, muốn bỏ hẳn thì xóa môn
            section.IsEnabled = !section.IsSelected || groups.Count > 1;
        }
        _isSyncingSections = false;

        // Nhóm đã đăng ký thì sinh viên đã có chỗ, số chỗ còn lại không còn ý nghĩa
        var isRegistered = Blueprint.RegisteredGroup is not null;
        SkippedFullSectionCount = isRegistered ? 0 : Sections.Count(x => x is { IsFull: true, IsSelected: false });
        HasOnlyFullSections = selected.All(x =>
            x.RemainingStudents <= 0 && (!isRegistered || x.Group != Blueprint.RegisteredGroup));
        Item = Blueprint.CoreCourse.WithSections(selected.OrderBy(x => x.Key).ToList());
    }

    private void ToggleSection(SelectableCourseSection section)
    {
        Blueprint.UpdateSections(list =>
        {
            var existing = list.FirstOrDefault(x => x.Group == section.Item.Group);
            if (section.IsSelected && existing is null) list.Add(section.Item);
            else if (!section.IsSelected && existing is not null && list.Count > 1) list.Remove(existing);
        });

        // Nhóm cuối cùng không bị bỏ nên danh sách không đổi, phải tự tích lại
        if (!section.IsSelected && Item.Sections.Any(x => x.Group == section.Item.Group)) section.IsSelected = true;
    }

    public void Dispose()
    {
        SelectedReplacement = null;
        _disposables.Dispose();
        _logger.LogDebug("{this} - {code}: disposed", nameof(SchedulingCourseViewModel), Item.Code);
    }
}