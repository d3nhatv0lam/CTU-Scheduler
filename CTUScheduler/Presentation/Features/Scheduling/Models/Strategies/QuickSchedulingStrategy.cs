using System.Collections.Generic;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;

public class QuickSchedulingStrategy : PlannedCourseSchedulingStrategyBase
{
    public override string Name => nameof(QuickSchedulingStrategy);
    public override int StartStepIndex => 1;

    public QuickSchedulingStrategy(
        IViewModelFactory factory,
        ICourseCatalogService courseCatalogService,
        IPlannedCourseStore plannedCourseStore)
        : base(factory, courseCatalogService, plannedCourseStore)
    {
    }

    protected override IReadOnlyList<CourseSection> ResolveSections(
        Course course,
        PlannedCourse plannedCourse,
        ICollection<string> fallbackCourseCodes)
    {
        return course.Sections;
    }
}
