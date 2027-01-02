using System.Collections.Generic;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public class PlannedCourseSectionMatcherTests
{
    [Fact]
    public void Match_WhenRegisteredAndGroupMatches_ReturnsOnlyMatchingSectionEvenWhenFull()
    {
        // Arrange
        var fullRegisteredSection = CreateSection("CT101", "01", remainingStudents: 0);
        var openOtherSection = CreateSection("CT101", "02", remainingStudents: 15);
        var course = CreateCourse("CT101", [fullRegisteredSection, openOtherSection]);
        var planned = CreatePlannedCourse("CT101", group: "01", isRegistered: true);

        // Act
        var result = PlannedCourseSectionMatcher.Match(course, planned);

        // Assert
        result.IsFallback.Should().BeFalse();
        result.Sections.Should().ContainSingle().Which.Should().Be(fullRegisteredSection);
    }

    [Fact]
    public void Match_WhenRegisteredGroupHasWhitespaceAndDifferentCase_MatchesNormalizedGroup()
    {
        // Arrange
        var matchedSection = CreateSection("CT101", "M01", remainingStudents: 5);
        var otherSection = CreateSection("CT101", "M02", remainingStudents: 10);
        var course = CreateCourse("CT101", [matchedSection, otherSection]);
        var planned = CreatePlannedCourse("CT101", group: " m01 ", isRegistered: true);

        // Act
        var result = PlannedCourseSectionMatcher.Match(course, planned);

        // Assert
        result.IsFallback.Should().BeFalse();
        result.Sections.Should().ContainSingle().Which.Should().Be(matchedSection);
    }

    [Fact]
    public void Match_WhenRegisteredGroupNotFoundInCatalog_FallsBackToAvailableSections()
    {
        // Arrange
        var section1 = CreateSection("CT101", "01", remainingStudents: 10);
        var section2 = CreateSection("CT101", "02", remainingStudents: 0);
        var course = CreateCourse("CT101", [section1, section2]);
        var planned = CreatePlannedCourse("CT101", group: "99", isRegistered: true);

        // Act
        var result = PlannedCourseSectionMatcher.Match(course, planned);

        // Assert
        result.IsFallback.Should().BeTrue();
        result.Sections.Should().Equal(section1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Match_WhenRegisteredGroupIsMissing_FallsBackToAvailableSections(string? group)
    {
        // Arrange
        var sections = new[] { CreateSection("CT101", "01", 5), CreateSection("CT101", "02", 0) };
        var course = CreateCourse("CT101", sections);
        var planned = CreatePlannedCourse("CT101", group: group, isRegistered: true);

        // Act
        var result = PlannedCourseSectionMatcher.Match(course, planned);

        // Assert
        result.IsFallback.Should().BeTrue();
        result.Sections.Should().Equal(sections[0]);
    }

    [Fact]
    public void Match_WhenNotRegistered_ReturnsAvailableSectionsWithoutFallback()
    {
        // Arrange
        var fullSection = CreateSection("CT102", "01", remainingStudents: 0);
        var openSection = CreateSection("CT102", "02", remainingStudents: 12);
        var course = CreateCourse("CT102", [fullSection, openSection]);
        var planned = CreatePlannedCourse("CT102", group: "01", isRegistered: false);

        // Act
        var result = PlannedCourseSectionMatcher.Match(course, planned);

        // Assert
        result.IsFallback.Should().BeFalse();
        result.Sections.Should().Equal(openSection);
    }

    [Fact]
    public void Match_WhenEverySectionIsFull_ReturnsAllSections()
    {
        var sections = new[] { CreateSection("CT102", "01", 0), CreateSection("CT102", "02", 0) };

        var result = PlannedCourseSectionMatcher.Match(
            CreateCourse("CT102", sections), CreatePlannedCourse("CT102", group: null, isRegistered: false));

        result.Sections.Should().Equal(sections);
    }

    [Theory]
    [InlineData("SHCVHT", true)]
    [InlineData(" shcvht ", true)]
    [InlineData("CT101", false)]
    [InlineData(null, false)]
    public void IsAdvisoryCourse_ChecksShcvhtCaseInsensitively(string? code, bool expected)
    {
        // Act
        var actual = PlannedCourseSectionMatcher.IsAdvisoryCourse(code);

        // Assert
        actual.Should().Be(expected);
    }

    private static Course CreateCourse(string code, IReadOnlyList<CourseSection> sections) =>
        new(code, $"Course {code}", 3, 30, 15, sections);

    private static CourseSection CreateSection(string code, string group, int remainingStudents) =>
        new(false, group.GetHashCode(), code, group, "GV A", "a@ctu.edu.vn", 60, remainingStudents, []);

    private static PlannedCourse CreatePlannedCourse(string code, string? group, bool isRegistered) =>
        new(code, $"Course {code}", 3, group, null, null, null, isRegistered);
}
