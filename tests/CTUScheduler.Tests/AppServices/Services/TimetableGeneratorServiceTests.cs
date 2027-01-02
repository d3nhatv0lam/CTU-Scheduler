using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Services.TimetableGeneratorService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;
using CTUScheduler.Core.Algorithms.Pruning;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Timetable;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CTUScheduler.Tests.AppServices.Services;

public class TimetableGeneratorServiceTests
{
    private readonly TimetableGeneratorService _service;

    public TimetableGeneratorServiceTests()
    {
        _service = new TimetableGeneratorService(NullLogger<TimetableGeneratorService>.Instance);
    }

    [Fact]
    public async Task Generate_WhenNoOverlaps_ShouldProduceAllCombinations()
    {
        // Course 1: 2 non-overlapping sections on Monday
        var set1 = new List<SectionChoice>
        {
            CreateChoice("CT101", 2, "12--------"),
            CreateChoice("CT101", 2, "--34------")
        };

        // Course 2: 1 section on Tuesday
        var set2 = new List<SectionChoice>
        {
            CreateChoice("CT102", 3, "12--------")
        };

        var sets = new List<IReadOnlyList<SectionChoice>> { set1, set2 };

        var results = (await _service.Generate(sets).FirstAsync()).Timetables;

        results.Should().NotBeNull();
        results.Should().HaveCount(2); // 2 x 1 = 2
    }

    [Fact]
    public async Task Generate_WhenSectionsOverlap_ShouldPruneConflictedTimetables()
    {
        // Course 1 on Monday 1..2
        var choice1 = CreateChoice("CT101", 2, "12--------");
        var set1 = new List<SectionChoice> { choice1 };

        // Course 2: Section A overlaps Monday 1..2, Section B is Tuesday
        var choice2A = CreateChoice("CT102", 2, "12--------"); // Overlaps choice1!
        var choice2B = CreateChoice("CT102", 3, "12--------"); // Non-overlapping
        var set2 = new List<SectionChoice> { choice2A, choice2B };

        var sets = new List<IReadOnlyList<SectionChoice>> { set1, set2 };

        var results = (await _service.Generate(sets).FirstAsync()).Timetables;

        // Only choice1 + choice2B is valid
        results.Should().HaveCount(1);
        results[0].Choices.Should().Contain(choice2B);
    }

    [Fact]
    public async Task Generate_WhenMaxCreditsPruningRuleProvided_ShouldPruneOverCreditTimetables()
    {
        // Course 1 (3 credits)
        var choice1 = CreateChoice("CT101", 2, "12--------");
        var set1 = new List<SectionChoice> { choice1 };

        // Course 2: Option A (4 credits) -> Total 3 + 4 = 7
        //           Option B (2 credits) -> Total 3 + 2 = 5
        var section2A = new CourseSection(false, 1, "CT102", "01", "GV", "gv@ctu.edu.vn", 40, 10,
            new[] { new ClassDay(3, "12--------", "P1") });
        var course2A = new Course("CT102", "Môn 2A", 4, 40, 0, new[] { section2A });
        var choice2A = new SectionChoice(course2A, section2A);

        var section2B = new CourseSection(false, 2, "CT102", "02", "GV", "gv@ctu.edu.vn", 40, 10,
            new[] { new ClassDay(3, "34--------", "P1") });
        var course2B = new Course("CT102", "Môn 2B", 2, 20, 0, new[] { section2B });
        var choice2B = new SectionChoice(course2B, section2B);

        var set2 = new List<SectionChoice> { choice2A, choice2B };
        var sets = new List<IReadOnlyList<SectionChoice>> { set1, set2 };

        // MaxCredits = 6 -> Choice 2A (total 7) should be pruned, only Choice 2B (total 5) should remain
        var options = new ScheduleGenerationOptions
        {
            AdditionalPruningRules = [new MaxCreditsPruningRule(6)]
        };

        var results = (await _service.Generate(sets, options).FirstAsync()).Timetables;

        results.Should().HaveCount(1);
        results[0].Choices.Should().Contain(choice2B);
    }

    [Fact]
    public async Task Generate_WithMaxResults_ShouldRespectLimit()
    {
        var set1 = new List<SectionChoice>
        {
            CreateChoice("CT101", 2, "1---------"),
            CreateChoice("CT101", 2, "-2--------"),
            CreateChoice("CT101", 2, "--3-------")
        };
        var set2 = new List<SectionChoice>
        {
            CreateChoice("CT102", 3, "1---------"),
            CreateChoice("CT102", 3, "-2--------")
        };
        var sets = new List<IReadOnlyList<SectionChoice>> { set1, set2 }; // 3 x 2 = 6 total

        var options = new ScheduleGenerationOptions
        {
            MaxResults = 3
        };

        var results = (await _service.Generate(sets, options).FirstAsync()).Timetables;

        results.Should().HaveCount(3);
    }

    [Fact]
    public async Task Generate_WhenFinished_IsNotPartial()
    {
        var result = await _service.Generate([[CreateChoice("CT101", 2, "1---------")]]).ToTask();

        result.IsPartial.Should().BeFalse();
    }

    [Fact]
    public async Task Generate_WhenTimedOut_ReturnsFoundTimetablesAndCompletes()
    {
        var options = new ScheduleGenerationOptions { MaxResults = 5, Timeout = TimeSpan.FromSeconds(1) };

        var result = await RunAsync(HugeSets(), options);

        result.IsPartial.Should().BeTrue();
        result.Timetables.Should().HaveCount(5);
    }

    [Fact]
    public async Task Generate_WhenTimedOutBeforeAnyMatch_ReturnsEmptyPartialResult()
    {
        var options = new ScheduleGenerationOptions
        {
            Timeout = TimeSpan.FromMilliseconds(100),
            AdditionalPostFilterRules = [new RejectAllRule()]
        };

        var result = await RunAsync(HugeSets(), options);

        result.IsPartial.Should().BeTrue();
        result.Timetables.Should().BeEmpty();
    }

    [Fact]
    public async Task Generate_WhenStoppedByCaller_ReturnsFoundTimetables()
    {
        using var stop = new CancellationTokenSource();
        var options = new ScheduleGenerationOptions
        {
            MaxResults = 5,
            CancellationToken = stop.Token,
            AdditionalPostFilterRules = [new StopAfterRule(stop, 50)]
        };

        var result = await RunAsync(HugeSets(), options);

        result.IsPartial.Should().BeTrue();
        result.Timetables.Should().HaveCount(5);
    }

    private Task<TimetableGenerationResult> RunAsync(
        IEnumerable<IReadOnlyList<SectionChoice>> sets, ScheduleGenerationOptions options) =>
        Task.Run(() => _service.Generate(sets, options).ToTask()).WaitAsync(TimeSpan.FromSeconds(10));

    // 20^12 tổ hợp, không thể duyệt hết trong thời gian test
    private static List<IReadOnlyList<SectionChoice>> HugeSets() =>
        Enumerable.Range(0, 12)
            .Select(c => (IReadOnlyList<SectionChoice>)Enumerable.Range(0, 20)
                .Select(_ => CreateChoice($"CT{c}", 2 + c % 6, c < 6 ? "1---------" : "-2--------"))
                .ToList())
            .ToList();

    private sealed class StopAfterRule(CancellationTokenSource stop, int count) : IPostFilterRule
    {
        private int _remaining = count;

        public bool IsSatisfied(ReadOnlySpan<SectionChoice> fullSchedule)
        {
            if (--_remaining == 0) stop.Cancel();
            return true;
        }
    }

    private sealed class RejectAllRule : IPostFilterRule
    {
        public bool IsSatisfied(ReadOnlySpan<SectionChoice> fullSchedule) => false;
    }

    private static SectionChoice CreateChoice(string courseCode, int day, string period)
    {
        var section = new CourseSection(
            IsCancelled: false,
            Key: 1,
            Code: courseCode,
            Group: "01",
            Lecturer: "Giảng viên",
            LecturerEmail: "gv@ctu.edu.vn",
            TotalStudents: 40,
            RemainingStudents: 10,
            ClassDays: new List<ClassDay> { new ClassDay(day, period, "Phòng 1") }
        );

        var course = new Course(courseCode, "Môn học " + courseCode, 3, 30, 0, new[] { section });
        return new SectionChoice(course, section);
    }
}
