using System;
using System.Collections.Generic;
using System.Linq;
using CTUScheduler.Core.Algorithms;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Timetable;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Core.Algorithms;

public class NoTimetableExplainerTests
{
    private const string Early = "123------";
    private const string Late = "------789";
    private static readonly AvoidanceSlot[] AvoidMonday = [new(DayOfWeek.Monday)];

    [Fact]
    public void NoCourses() => Explain([]).Kind.Should().Be(NoTimetableReasonKind.NoCourses);

    [Fact]
    public void TooManyCredits_CountsCheapestAlternativeOfEachSet()
    {
        var sets = new[]
        {
            Set(Choice("A", 2, Early, credits: 4), Choice("A2", 2, Early, credits: 3)),
            Set(Choice("B", 3, Early, credits: 3))
        };

        Explain(sets, maxCredits: 6).Kind.Should().NotBe(NoTimetableReasonKind.TooManyCredits);
        var reason = Explain(sets, maxCredits: 5);

        reason.Kind.Should().Be(NoTimetableReasonKind.TooManyCredits);
        reason.MinimumCredits.Should().Be(6);
    }

    [Fact]
    public void Avoidance_NamesCourseWithoutRemainingSections()
    {
        var reason = Explain([Set(Choice("A", 3, Early)), Set(Choice("B", 2, Early), Choice("B", 2, Late))], avoid: AvoidMonday);

        reason.Kind.Should().Be(NoTimetableReasonKind.BlockedByAvoidance);
        Codes(reason).Should().Equal("B");
    }

    [Fact]
    public void Avoidance_IsNotBlamedWhenAnAlternativeStillFits()
    {
        var reason = Explain([Set(Choice("A", 2, Early), Choice("A2", 3, Early))], avoid: AvoidMonday);

        reason.Kind.Should().Be(NoTimetableReasonKind.Unknown);
    }

    [Fact]
    public void AlwaysOverlapping_NamesBothCourses()
    {
        var reason = Explain([Set(Choice("A", 2, Early)), Set(Choice("B", 3, Early)), Set(Choice("C", 2, Early))]);

        reason.Kind.Should().Be(NoTimetableReasonKind.AlwaysOverlapping);
        Codes(reason).Should().Equal("A", "C");
    }

    [Fact]
    public void OverlapCausedByAvoidance_IsReportedAsSuch()
    {
        var reason = Explain(
            [Set(Choice("A", 3, Early)), Set(Choice("B", 3, Early), Choice("B", 2, Early))], avoid: AvoidMonday);

        reason.Kind.Should().Be(NoTimetableReasonKind.OverlappingAfterAvoidance);
        Codes(reason).Should().Equal("A", "B");
    }

    [Fact]
    public void ThreeWayConflict_IsUnknown()
    {
        IReadOnlyList<SectionChoice> Either(string code) => Set(Choice(code, 2, Early), Choice(code, 3, Early));

        Explain([Either("A"), Either("B"), Either("C")]).Kind.Should().Be(NoTimetableReasonKind.Unknown);
    }

    private static NoTimetableReason Explain(
        IReadOnlyList<IReadOnlyList<SectionChoice>> sets, int? maxCredits = null, AvoidanceSlot[]? avoid = null) =>
        NoTimetableExplainer.Explain(sets, maxCredits, avoid ?? []);

    private static IEnumerable<string> Codes(NoTimetableReason reason) => reason.Courses.Select(x => x.Code);
    private static IReadOnlyList<SectionChoice> Set(params SectionChoice[] choices) => choices;

    private static SectionChoice Choice(string code, int day, string period, int credits = 3)
    {
        var section = new CourseSection(false, 1, code, "01", "GV", "", 40, 10, [new ClassDay(day, period, "R")]);
        return new SectionChoice(new Course(code, code, credits, 30, 0, [section]), section);
    }
}
