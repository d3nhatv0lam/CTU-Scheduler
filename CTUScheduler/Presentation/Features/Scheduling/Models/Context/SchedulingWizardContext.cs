using System;
using System.Collections.Generic;
using DynamicData;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Context;

public partial class SchedulingWizardContext : ReactiveObject, IDisposable
{
    private readonly IDisposable _cleanUpTrigger;
    private readonly List<string> _loadWarnings = [];

    [Reactive] private int _loadedCourseCount;
    [Reactive] private int _totalCourseCount;
    [Reactive] private DateTimeOffset? _seatsUpdatedAt;

    /// <summary>Mã các môn đã yêu cầu nhưng không lấy được, có thể thử tải lại</summary>
    [Reactive] private IReadOnlyList<string> _missingCourseCodes = [];

    public SourceList<CourseBlueprint> CourseBlueprints { get; } = new();
    public IReadOnlyList<string> LoadWarnings => _loadWarnings;

    public void AddLoadWarning(string message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            _loadWarnings.Add(message);
        }
    }

    public void ClearLoadWarnings()
    {
        _loadWarnings.Clear();
    }

    public SchedulingWizardContext()
    {
        _cleanUpTrigger = CourseBlueprints.Connect()
            .DisposeMany()
            .Subscribe();
    }

    public void Dispose()
    {
        foreach (var item in CourseBlueprints.Items)
        {
            item.Dispose();
        }
        _cleanUpTrigger.Dispose();
        CourseBlueprints.Dispose();
    }
}
