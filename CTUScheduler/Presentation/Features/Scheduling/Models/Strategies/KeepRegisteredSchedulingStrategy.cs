using System.Collections.Generic;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Services.Factories;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;

public class KeepRegisteredSchedulingStrategy : PlannedCourseSchedulingStrategyBase
{
    private readonly ILogger<KeepRegisteredSchedulingStrategy> _logger;

    public override string Name => nameof(KeepRegisteredSchedulingStrategy);
    public override int StartStepIndex => 0;

    public KeepRegisteredSchedulingStrategy(
        IViewModelFactory factory,
        ICourseCatalogService courseCatalogService,
        IPlannedCourseStore plannedCourseStore,
        ILogger<KeepRegisteredSchedulingStrategy> logger)
        : base(factory, courseCatalogService, plannedCourseStore)
    {
        _logger = logger;
    }

    protected override IReadOnlyList<CourseSection> ResolveSections(
        Course course,
        PlannedCourse plannedCourse,
        ICollection<string> fallbackCourseCodes)
    {
        var result = PlannedCourseSectionMatcher.Match(course, plannedCourse);
        if (result.IsFallback)
        {
            fallbackCourseCodes.Add(course.Code);
        }

        return result.Sections;
    }

    protected override void OnCoursesInjected(
        SchedulingWizardContext context,
        IReadOnlyList<string> fallbackCourseCodes)
    {
        if (fallbackCourseCodes.Count == 0)
        {
            return;
        }

        _logger.LogWarning(
            "Could not match registered sections for courses {CourseCodes}; falling back to all catalog sections",
            fallbackCourseCodes);

        var joinedCodes = string.Join(", ", fallbackCourseCodes);
        context.AddLoadWarning(
            $"Không tìm thấy nhóm đã đăng ký cho {joinedCodes}, đã nạp toàn bộ nhóm để bạn chọn lại.");
    }
}
