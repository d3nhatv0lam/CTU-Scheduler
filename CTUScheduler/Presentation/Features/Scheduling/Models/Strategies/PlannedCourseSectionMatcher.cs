using System;
using System.Collections.Generic;
using System.Linq;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;

public readonly record struct SectionMatchResult(IReadOnlyList<CourseSection> Sections, bool IsFallback);

public static class PlannedCourseSectionMatcher
{
    public const string AdvisoryCourseCode = "SHCVHT";

    public static bool IsAdvisoryCourse(string? courseCode)
    {
        return string.Equals(courseCode?.Trim(), AdvisoryCourseCode, StringComparison.OrdinalIgnoreCase);
    }

    public static SectionMatchResult Match(Course course, PlannedCourse plannedCourse)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(plannedCourse);

        if (!plannedCourse.IsRegistered)
        {
            return new SectionMatchResult(course.Sections, IsFallback: false);
        }

        if (string.IsNullOrWhiteSpace(plannedCourse.Group))
        {
            return new SectionMatchResult(course.Sections, IsFallback: true);
        }

        var targetGroup = plannedCourse.Group.Trim();
        var matchedSections = course.Sections
            .Where(section => string.Equals(section.Group?.Trim(), targetGroup, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matchedSections.Count > 0)
        {
            return new SectionMatchResult(matchedSections, IsFallback: false);
        }

        return new SectionMatchResult(course.Sections, IsFallback: true);
    }
}
