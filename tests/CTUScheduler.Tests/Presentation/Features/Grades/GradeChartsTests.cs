using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Academic.Grades;
using CTUScheduler.Core.Models.Settings;
using CTUScheduler.Presentation.Features.Grades.Helpers;
using CTUScheduler.Presentation.Features.Grades.ViewModels.Components;
using CTUScheduler.Presentation.Services.Theme;
using FluentAssertions;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using NSubstitute;
using ReactiveUI;
using ReactiveUI.Builder;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Features.Grades;

public class GradeChartsTests
{
    static GradeChartsTests()
    {
        try
        {
            RxAppBuilder.CreateReactiveUIBuilder()
                .WithCoreServices()
                .BuildApp();
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static GradeTranscript CreateSampleTranscript()
    {
        var sem1Courses = new List<CourseGrade>
        {
            new(1, "XH023", "Anh văn căn bản 1", true, null, 4, "M", GradeLetter.M, null, "*(BL)", true),
            new(2, "CT100", "Kỹ năng học đại học", false, "D01", 2, "A", GradeLetter.A, 9.4, null, true),
            new(3, "SHCVHT", "Cố vấn học tập sinh hoạt lớp", false, "D23", 0, null, GradeLetter.Unknown, null, null, false),
            new(4, "CT199", "Môn ví dụ rớt", false, "01", 3, "F", GradeLetter.F, 2.5, null, false)
        };
        var sem1 = new SemesterGrade(2023, 1, sem1Courses, new SemesterGradeSummary(6, 10, 3.79, 4.00, 83));

        var sem3Courses = new List<CourseGrade>
        {
            new(1, "ML016", "Kinh tế chính trị Mác - Lênin", false, "12", 2, "B+", GradeLetter.BPlus, 8.2, null, true)
        };
        var sem3 = new SemesterGrade(2023, 3, sem3Courses, new SemesterGradeSummary(2, 12, 3.50, 3.94, null));

        var currentCourses = new List<CourseGrade>
        {
            new(1, "CT287", "Kiểm chứng mô hình", false, "01", 3, "A", GradeLetter.A, 9.2, null, false)
        };
        var currentSem = new SemesterGrade(2026, 1, currentCourses, null);

        return new GradeTranscript(
            [currentSem, sem3, sem1],
            new DateTimeOffset(2026, 11, 28, 16, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void GradeStatisticsHelper_BuildSemesterTrends_SortsChronologicallyAndSkipsUnfinalized()
    {
        var trends = GradeStatisticsHelper.BuildSemesterTrends(CreateSampleTranscript());

        trends.Should().HaveCount(2);
        trends[0].ShortLabel.Should().Be("HK1 (23-24)");
        trends[0].ConductScore.Should().Be(83);
        trends[1].ShortLabel.Should().Be("HK3 (23-24)");
        trends[1].ConductScore.Should().BeNull();
        trends[1].TotalAccumulatedCredits.Should().Be(12);
    }

    [Fact]
    public void GradeStatisticsHelper_BuildLetterDistribution_ComputesCreditsAndCountsAccurately()
    {
        var transcript = CreateSampleTranscript();

        var byCredits = GradeStatisticsHelper.BuildLetterDistribution(transcript, byCredits: true);
        byCredits.Should().Contain(p => p.Letter == GradeLetter.A && p.Credits == 5 && p.CourseCount == 2);
        byCredits.Should().Contain(p => p.Letter == GradeLetter.M && p.Credits == 4 && p.CourseCount == 1);
        byCredits.Should().NotContain(p => p.Letter == GradeLetter.Unknown);

        var byCourses = GradeStatisticsHelper.BuildLetterDistribution(transcript, byCredits: false);
        byCourses.Should().Contain(p => p.Letter == GradeLetter.A && p.Value == 2);
        byCourses.Should().Contain(p => p.Letter == GradeLetter.F && p.Value == 1);
    }

    [Fact]
    public void GradeStatisticsHelper_BuildCourseScorePoints_FiltersAndPreservesChronologicalOrder()
    {
        var transcript = CreateSampleTranscript();

        var allScored = GradeStatisticsHelper.BuildCourseScorePoints(transcript);
        allScored.Should().HaveCount(4);
        allScored[0].CourseCode.Should().Be("CT100");
        allScored[1].CourseCode.Should().Be("CT199");
        allScored[2].CourseCode.Should().Be("ML016");
        allScored[3].CourseCode.Should().Be("CT287");

        var filteredYear = GradeStatisticsHelper.BuildCourseScorePoints(transcript, 2023, 3);
        filteredYear.Should().ContainSingle(p => p.CourseCode == "ML016");
    }

    [Fact]
    public async Task GradeChartsViewModel_UpdatesSeriesWhenTranscriptModeOrThemeChanges()
    {
        using var themeSubject = new Subject<AppTheme>();
        var themeService = Substitute.For<IThemeService>();
        themeService.CurrentTheme.Returns(AppTheme.Light);
        themeService.ThemeChanged.Returns(themeSubject);

        using var vm = new GradeChartsViewModel(themeService);
        var initialLoaded = vm.WhenAnyValue(
                x => x.ConductSeries,
                x => x.MobileConductSeries,
                x => x.MobileDistributionSeries,
                x => x.FilteredCourseScorePoints)
            .FirstAsync(x => x.Item1.Length == 1 && x.Item2.Length == 1 && x.Item3.Length > 0 && x.Item4.Count == 4)
            .ToTask();
        vm.UpdateTranscript(CreateSampleTranscript());
        await initialLoaded.WaitAsync(TimeSpan.FromSeconds(2));

        vm.HasGpaData.Should().BeTrue();
        vm.GpaSeries.Should().HaveCount(2);
        vm.HasCreditData.Should().BeTrue();
        vm.CreditSeries.Should().HaveCount(2);
        vm.HasConductData.Should().BeTrue();
        vm.ConductSeries.Should().ContainSingle();
        vm.HasDistributionData.Should().BeTrue();
        vm.DistributionSeries.Should().NotBeEmpty();
        vm.HasCourseScoreData.Should().BeTrue();
        vm.CourseFilterOptions.Should().HaveCount(3);

        vm.IsDistributionByCourses = true;
        vm.IsDistributionByCredits.Should().BeFalse();

        vm.SemesterTrends.Should().HaveCount(2);
        vm.ShowMobileTrendRangeToggle.Should().BeFalse();
        vm.DistributionItems.Should().NotBeEmpty();
        vm.MobileDistributionSeries.Should().NotBeEmpty();
        vm.MobileGpaSeries.Should().HaveCount(2);
        vm.MobileCreditSeries.Should().HaveCount(2);
        vm.MobileCreditYAxes.Should().HaveCount(2);
        vm.MobileCreditYAxes[0].Position.Should().Be(AxisPosition.Start);
        vm.MobileCreditYAxes[1].Position.Should().Be(AxisPosition.End);
        (vm.MobileCreditSeries[0] as ColumnSeries<int>)!.ScalesYAt.Should().Be(0);
        (vm.MobileCreditSeries[1] as LineSeries<int>)!.ScalesYAt.Should().Be(1);
        vm.MobileConductSeries.Should().ContainSingle();
        vm.FilteredCourseScorePoints.Should().HaveCount(4);
        vm.MobileTrendChartWidth.Should().BeGreaterThanOrEqualTo(310);

        var lightLegendColor = vm.LegendTextPaint.Color;
        var lightTooltipBgColor = vm.TooltipBackgroundPaint.Color;
        var themeUpdated = vm.WhenAnyValue(x => x.LegendTextPaint, x => x.TooltipBackgroundPaint)
            .FirstAsync(p => p.Item1.Color != lightLegendColor && p.Item2.Color != lightTooltipBgColor)
            .ToTask();

        themeSubject.OnNext(AppTheme.Dark);
        await themeUpdated.WaitAsync(TimeSpan.FromSeconds(2));

        vm.LegendTextPaint.Color.Should().NotBe(lightLegendColor);
        vm.TooltipBackgroundPaint.Color.Should().NotBe(lightTooltipBgColor);
    }

    [Fact]
    public async Task GradeChartsViewModel_WhenMoreThanSixSemesters_SupportsMobileRecentRangeToggleWithoutAffectingDesktop()
    {
        var semesters = new List<SemesterGrade>();
        for (int i = 0; i < 8; i++)
        {
            int year = 2022 + (i / 2);
            int term = (i % 2) + 1;
            var courses = new List<CourseGrade>
            {
                new(1, $"CT10{i}", $"Học phần {i}", false, "01", 3, "A", GradeLetter.A, 9.0, null, true)
            };
            semesters.Add(new SemesterGrade(year, term, courses, new SemesterGradeSummary(3, (i + 1) * 3, 3.6, 3.6, 85)));
        }

        var transcript = new GradeTranscript(semesters, new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
        using var themeSubject = new Subject<AppTheme>();
        var themeService = Substitute.For<IThemeService>();
        themeService.CurrentTheme.Returns(AppTheme.Light);
        themeService.ThemeChanged.Returns(themeSubject);

        using var vm = new GradeChartsViewModel(themeService);
        var initialLoaded = vm.WhenAnyValue(x => x.ConductXAxes, x => x.MobileConductXAxes)
            .FirstAsync(x => x.Item1.Length > 0 && x.Item2.Length > 0)
            .ToTask();
        vm.UpdateTranscript(transcript);
        await initialLoaded.WaitAsync(TimeSpan.FromSeconds(2));

        vm.ShowMobileTrendRangeToggle.Should().BeTrue();
        vm.GpaXAxes[0].Labels.Should().HaveCount(8);
        vm.MobileGpaXAxes[0].Labels.Should().HaveCount(8);

        vm.IsMobileRecentRangeOnly = true;

        vm.GpaXAxes[0].Labels.Should().HaveCount(8);
        vm.CreditXAxes[0].Labels.Should().HaveCount(8);
        vm.ConductXAxes[0].Labels.Should().HaveCount(8);
        vm.MobileGpaXAxes[0].Labels.Should().HaveCount(6);
        vm.MobileCreditXAxes[0].Labels.Should().HaveCount(6);
        vm.MobileConductXAxes[0].Labels.Should().HaveCount(6);
    }
}
