using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Linq;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using DynamicData;
using DynamicData.Binding;
using ReactiveUI;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Context;

public class CourseBlueprint : ReactiveObject, IDisposable
{
    private readonly IDisposable _disposable;
    private readonly SourceList<CourseSection> _sectionsSource = new();
    private readonly HashSet<string> _initialGroups;
    private readonly ReadOnlyObservableCollection<CourseSection> _sections;

    public Course CoreCourse { get; }

    /// <summary>Nhóm sinh viên đã đăng ký, null nếu môn chưa đăng ký</summary>
    public string? RegisteredGroup { get; init; }

    /// <summary>Người dùng đã đổi các nhóm so với lúc nạp</summary>
    public bool IsEdited => !_initialGroups.SetEquals(_sectionsSource.Items.Select(x => x.Group));

    public ReadOnlyObservableCollection<CourseSection> Sections => _sections;
    public IObservable<IChangeSet<CourseSection>> SectionsSourceChanges => _sectionsSource.Connect();

    public CourseBlueprint(Course course, IEnumerable<CourseSection> selectedSections)
    {
        CoreCourse = course;
        _sectionsSource.AddRange(selectedSections);
        _initialGroups = _sectionsSource.Items.Select(x => x.Group).ToHashSet();

        _disposable = _sectionsSource.Connect()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Sort(SortExpressionComparer<CourseSection>.Ascending(s => s.Key))
            .Bind(out _sections)
            .Subscribe();
    }
    
    public void UpdateSections(Action<IExtendedList<CourseSection>> updateAction)
    {
        _sectionsSource.Edit(updateAction);
    }

    public void Dispose()
    {
        _disposable.Dispose();
        _sectionsSource.Dispose();
    }
}