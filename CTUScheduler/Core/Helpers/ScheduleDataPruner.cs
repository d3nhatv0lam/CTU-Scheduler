using System.Collections.Generic;
using System.Linq;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Academic.Curriculum.Schedule;

namespace CTUScheduler.Core.Helpers;

public static class ScheduleDataPruner
{
    /// <summary>
    /// Optimizes the provided courses and profiles by removing empty profiles and unreferenced course sections.
    /// Pure function: does not mutate the input collections.
    /// </summary>
    public static (IReadOnlyList<Course> Courses, IReadOnlyList<ScheduleProfile> Profiles) Prune(
        IEnumerable<Course>? courses,
        IEnumerable<ScheduleProfile>? profiles)
    {
        if (profiles is null)
        {
            return ([], []);
        }

        var validProfiles = profiles
            .Where(t => t.SavedCourseGroupKeys.Count > 0)
            .ToList();

        if (courses is null || validProfiles.Count == 0)
        {
            return ([], validProfiles);
        }

        var requiredKeys = validProfiles
            .SelectMany(t => t.SavedCourseGroupKeys)
            .Select(kvp => (Code: kvp.Key, Group: kvp.Value))
            .ToHashSet();

        var prunedCourses = new List<Course>();
        foreach (var course in courses)
        {
            var validSections = course.Sections
                .Where(section => requiredKeys.Contains((course.Code, section.Group)))
                .ToList();

            if (validSections.Count > 0)
            {
                prunedCourses.Add(course with { Sections = validSections });
            }
        }

        return (prunedCourses, validProfiles);
    }
}