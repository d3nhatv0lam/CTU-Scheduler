using System;
using System.Collections.Generic;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;
using DynamicData;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;

public abstract class PlannedCourseSchedulingStrategyBase : SchedulingStrategy
{
    private readonly ICourseCatalogService _courseCatalogService;
    private readonly IPlannedCourseStore _plannedCourseStore;

    protected PlannedCourseSchedulingStrategyBase(
        IViewModelFactory factory,
        ICourseCatalogService courseCatalogService,
        IPlannedCourseStore plannedCourseStore) : base(factory)
    {
        _courseCatalogService = courseCatalogService;
        _plannedCourseStore = plannedCourseStore;
    }

    public override async Task<IWizardStep[]> CreateStepsAsync(
        SchedulingWizardContext context,
        CompositeDisposable disposables,
        CancellationToken cancellationToken = default)
    {
        await InjectPlannedCoursesAsync(context, cancellationToken);

        var step1 = Factory.Create<FindCourseViewModel, SchedulingWizardContext>(context)
            .DisposeWith(disposables);
        var step2 = Factory.Create<TimetableSchedulerViewModel, SchedulingWizardContext>(context)
            .DisposeWith(disposables);

        return [step1, step2];
    }

    protected abstract IReadOnlyList<CourseSection> ResolveSections(
        Course course,
        PlannedCourse plannedCourse,
        ICollection<string> fallbackCourseCodes);

    protected virtual void OnCoursesInjected(
        SchedulingWizardContext context,
        IReadOnlyList<string> fallbackCourseCodes)
    {
    }

    private async Task InjectPlannedCoursesAsync(
        SchedulingWizardContext context,
        CancellationToken cancellationToken)
    {
        var plannedByCode = BuildPlannedCourseLookup(_plannedCourseStore.Current ?? []);
        if (plannedByCode.Count == 0)
        {
            return;
        }

        var blueprints = new List<CourseBlueprint>();
        var fallbackCodes = new List<string>();

        await foreach (var course in _courseCatalogService.FetchCoursesBatchAsync(
                           plannedByCode.Keys,
                           cancellationToken: cancellationToken))
        {
            var normalizedCode = course.Code?.Trim();
            if (string.IsNullOrEmpty(normalizedCode) ||
                !plannedByCode.TryGetValue(normalizedCode, out var plannedCourse))
            {
                continue;
            }

            var sections = ResolveSections(course, plannedCourse, fallbackCodes);
            if (sections.Count > 0)
            {
                blueprints.Add(new CourseBlueprint(course, sections));
            }
        }

        if (blueprints.Count > 0)
        {
            context.CourseBlueprints.AddRange(blueprints);
        }

        OnCoursesInjected(context, fallbackCodes);
    }

    private static Dictionary<string, PlannedCourse> BuildPlannedCourseLookup(
        IReadOnlyList<PlannedCourse> plannedCourses)
    {
        var lookup = new Dictionary<string, PlannedCourse>(StringComparer.OrdinalIgnoreCase);

        foreach (var course in plannedCourses)
        {
            if (string.IsNullOrWhiteSpace(course.Code) ||
                PlannedCourseSectionMatcher.IsAdvisoryCourse(course.Code))
            {
                continue;
            }

            var key = course.Code.Trim();
            if (!lookup.TryGetValue(key, out var existing) || (!existing.IsRegistered && course.IsRegistered))
            {
                lookup[key] = course;
            }
        }

        return lookup;
    }
}
