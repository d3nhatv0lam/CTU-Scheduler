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
            return new SectionMatchResult(GetDefaultSections(course), IsFallback: false);
        }

        if (string.IsNullOrWhiteSpace(plannedCourse.Group))
        {
            return new SectionMatchResult(GetDefaultSections(course), IsFallback: true);
        }

        var targetGroup = plannedCourse.Group.Trim();
        var matchedSections = course.Sections
            .Where(section => string.Equals(section.Group?.Trim(), targetGroup, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matchedSections.Count > 0)
        {
            return new SectionMatchResult(matchedSections, IsFallback: false);
        }

        return new SectionMatchResult(GetDefaultSections(course), IsFallback: true);
    }

    /// <summary>Các nhóm còn chỗ, hoặc mọi nhóm nếu môn đã hết chỗ toàn bộ</summary>
    private static IReadOnlyList<CourseSection> GetDefaultSections(Course course)
    {
        var available = course.Sections.Where(section => section.RemainingStudents > 0).ToList();
        return available.Count > 0 ? available : course.Sections;
    }
}
