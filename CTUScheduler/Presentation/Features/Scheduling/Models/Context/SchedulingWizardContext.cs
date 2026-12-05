using System;
using System.Collections.Generic;
using DynamicData;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Context;

public class SchedulingWizardContext : IDisposable
{
    private readonly IDisposable _cleanUpTrigger;
    private readonly List<string> _loadWarnings = [];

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