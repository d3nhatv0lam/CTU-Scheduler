using System.Collections.Generic;
using CTUScheduler.Core.Helpers;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Academic.Curriculum.Schedule;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Core.Helpers;

public class ScheduleDataPrunerTests
{
    private static Course CreateCourse(string code, params string[] groups)
    {
        var sections = new List<CourseSection>();
        for (var i = 0; i < groups.Length; i++)
        {
            sections.Add(new CourseSection(
                IsCancelled: false,
                Key: i + 1,
                Code: code,
                Group: groups[i],
                Lecturer: "GV",
                LecturerEmail: "gv@ctu.edu.vn",
                TotalStudents: 40,
                RemainingStudents: 10,
                ClassDays: []));
        }

        return new Course(code, $"Course {code}", 3, 30, 0, sections);
    }

    [Fact]
    public void Prune_RemovesEmptyProfilesAndUnreferencedSections_WithoutMutatingInputProfiles()
    {
        var courses = new List<Course>
        {
            CreateCourse("CT101", "01", "02"),
            CreateCourse("CT102", "01")
        };

        var emptyProfile = new ScheduleProfile { Name = "Empty" };
        var validProfile = new ScheduleProfile
        {
            Name = "Valid",
            SavedCourseGroupKeys = new Dictionary<string, string>
            {
                ["CT101"] = "02"
            }
        };
        var inputProfiles = new List<ScheduleProfile> { emptyProfile, validProfile };

        var (prunedCourses, prunedProfiles) = ScheduleDataPruner.Prune(courses, inputProfiles);

        inputProfiles.Should().HaveCount(2);
        prunedProfiles.Should().ContainSingle().Which.Should().BeSameAs(validProfile);
        prunedCourses.Should().ContainSingle();
        prunedCourses[0].Code.Should().Be("CT101");
        prunedCourses[0].Sections.Should().ContainSingle().Which.Group.Should().Be("02");
    }

    [Fact]
    public void Prune_WhenAllProfilesEmpty_ReturnsEmptyCoursesAndEmptyProfiles()
    {
        var courses = new List<Course> { CreateCourse("CT101", "01") };
        var profiles = new List<ScheduleProfile> { new() { Name = "Empty" } };

        var (prunedCourses, prunedProfiles) = ScheduleDataPruner.Prune(courses, profiles);

        prunedCourses.Should().BeEmpty();
        prunedProfiles.Should().BeEmpty();
        profiles.Should().ContainSingle();
    }
}
