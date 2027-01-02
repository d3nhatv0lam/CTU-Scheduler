using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.ScheduleExport;
using CTUScheduler.AppServices.Services.ScheduleService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Timetable;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.ControlRenderer;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;
using static CTUScheduler.Tests.ReactiveUiTestSetup;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public sealed class TimetableRegenerationTests : IDisposable
{
    private readonly SchedulingWizardContext _context = new();
    private readonly TimetableSchedulerViewModel _vm;
    private readonly FakeGenerator _generator = new();

    public TimetableRegenerationTests()
    {
        var profileQuery = Substitute.For<IProfileQueryService>();
        profileQuery.ProfileUsageState.Returns(Observable.Return(new ProfileUsageState(0, 2)));
        var factory = Substitute.For<IViewModelFactory>();
        factory.Create(Arg.Any<Type>(), Arg.Any<object>()).Returns(call => new TimetablePreviewViewModel(
            (IEnumerable<SectionChoice>)call[1],
            Substitute.For<IScheduleExportService>(),
            Substitute.For<IControlRendererService>(),
            Substitute.For<ITimetablePreviewRenderer>(),
            Substitute.For<IUserInteractionService>(),
            Substitute.For<IThemeService>()));

        _vm = new TimetableSchedulerViewModel(
            _context,
            Substitute.For<IScheduleRegistrationService>(),
            _generator,
            Substitute.For<IUserSessionService>(),
            Substitute.For<ICtuSessionAccessor>(),
            Substitute.For<IUserInteractionService>(),
            profileQuery,
            factory,
            new PlannedCourseLoader(
                Substitute.For<ICourseCatalogService>(), Substitute.For<ICourseRegistrationService>(),
                Substitute.For<IPlannedCourseStore>(), NullLogger<PlannedCourseLoader>.Instance),
            NullLoggerFactory.Instance);

        var sections = Enumerable.Range(1, 4)
            .Select(g => new CourseSection(false, g, "CT101", g.ToString(), "GV", "", 40, 10, []))
            .ToList();
        var blueprint = new CourseBlueprint(new Course("CT101", "CT101", 3, 30, 0, sections), sections.Take(3));
        OnUi(() => _context.CourseBlueprints.Edit(list => list.Add(blueprint)));
        WaitUntil(() => Courses.Count == 1);
    }

    [Fact]
    public void Regenerate_KeepsSelectedTimetableFirstWithoutDuplicatingIt()
    {
        GenerateFirstResult();
        var selected = Timetables.Last();
        OnUi(() => { selected.IsSelected = true; });

        OnUi(() => { Courses[0].Sections[3].IsSelected = true; });

        WaitUntil(() => Timetables.Count == 4);
        Timetables[0].Should().BeSameAs(selected);
        Timetables.Select(Group).Should().OnlyHaveUniqueItems();
        _vm.PaginationTimeTableViewModel.GetSelectedItems().Should().Equal(selected);
    }

    [Fact]
    public void Regenerate_KeepsSelectedTimetableThatNoLongerFits()
    {
        GenerateFirstResult();
        var selected = Timetables.Single(x => Group(x) == "1");
        OnUi(() => { selected.IsSelected = true; });

        OnUi(() => { Courses[0].Sections[0].IsSelected = false; });

        WaitUntil(() => _generator.CallCount == 2 && Timetables.Count == 3);
        Timetables.Select(Group).Should().BeEquivalentTo("1", "2", "3");
        Timetables[0].Should().BeSameAs(selected);
    }

    [Fact]
    public void KeptTimetables_StillCountTowardsSelectionLimit()
    {
        GenerateFirstResult();
        OnUi(() => { Timetables[0].IsSelected = true; });
        OnUi(() => { Timetables[1].IsSelected = true; });

        OnUi(() => { Courses[0].Sections[3].IsSelected = true; });

        WaitUntil(() => Timetables.Count == 4 && Timetables.Count(x => !x.IsEnabled) == 2);
        Timetables.Where(x => !x.IsEnabled).Should().OnlyContain(x => !x.IsSelected);
    }

    [Fact]
    public void ChangeWhileGenerating_CancelsOldRunAndShowsOnlyLatestResult()
    {
        GenerateFirstResult();
        _generator.BlockNextCall = true;
        OnUi(() => { Courses[0].Sections[3].IsSelected = true; });
        WaitUntil(() => _generator.CallCount == 2);

        OnUi(() => { Courses[0].Sections[0].IsSelected = false; });

        WaitUntil(() => _generator.CallCount == 3 && _generator.BlockedTokenCancelled);
        WaitUntil(() => Timetables.Count == 3 && Timetables.All(x => Group(x) != "1"));
        WaitUntil(() => !IsExecuting());
    }

    [Fact]
    public async Task WhileEditingCourses_WaitsUntilEditingIsFinished()
    {
        GenerateFirstResult();
        OnUi(() => { _vm.IsEditingCourses = true; });

        OnUi(() => { Courses[0].Sections[3].IsSelected = true; });
        await Task.Delay(700);
        _generator.CallCount.Should().Be(1);

        OnUi(() => { _vm.IsEditingCourses = false; });

        WaitUntil(() => Timetables.Count == 4);
        await Task.Delay(600);
        _generator.CallCount.Should().Be(2, "một lần sửa chỉ xếp lại một lần");
    }

    [Fact]
    public async Task ClosingEditorWithoutChanges_DoesNotRegenerate()
    {
        GenerateFirstResult();

        OnUi(() => { _vm.IsEditingCourses = true; });
        OnUi(() => { _vm.IsEditingCourses = false; });

        await Task.Delay(100);
        _generator.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task UndoingAChange_DoesNotRegenerate()
    {
        GenerateFirstResult();

        OnUi(() => { Courses[0].Sections[3].IsSelected = true; });
        OnUi(() => { Courses[0].Sections[3].IsSelected = false; });

        await Task.Delay(700);
        _generator.CallCount.Should().Be(1);
    }

    [Fact]
    public void RemovingLastCourse_ClearsTimetablesAndSaysWhy()
    {
        GenerateFirstResult();

        OnUi(() => { _vm.RemoveCourseCommand.Execute(Courses[0]).Subscribe(); });

        WaitUntil(() => _vm.HasNoResults && Timetables.Count == 0);
        _vm.NoResultsMessage.Should().Contain("Chưa có môn");
    }

    [Fact]
    public void NoNewTimetable_StillShowsSelectedOnesWithReason()
    {
        GenerateFirstResult();
        var selected = Timetables[0];
        OnUi(() => { selected.IsSelected = true; });

        OnUi(() => { _vm.RemoveCourseCommand.Execute(Courses[0]).Subscribe(); });

        WaitUntil(() => _vm.StatusMessage.Contains("Chưa có môn") && Timetables.Count == 1);
        Timetables.Should().Equal(selected);
        _vm.HasNoResults.Should().BeFalse();
    }

    [Fact]
    public void WhileAddingCourses_FirstGenerationWaits()
    {
        OnUi(() => { _vm.IsAddingCourses = true; });
        Thread.Sleep(700);
        _generator.CallCount.Should().Be(0);

        OnUi(() => { _vm.IsAddingCourses = false; });

        WaitUntil(() => Timetables.Count == 3);
    }

    private IReadOnlyList<SchedulingCourseViewModel> Courses => _vm.SchedulingCourseCoordinatorVM.SchedulingCourses;
    private IReadOnlyList<SelectableTimetableLayout> Timetables =>
        OnUi(() => _vm.PaginationTimeTableViewModel.PagedData.ToList());

    private static string Group(SelectableTimetableLayout x) =>
        x.Item.Choices[0].Section.Group;

    private bool IsExecuting() => _vm.GenerateTimeTableCommand.IsExecuting.FirstAsync().Wait();

    private void GenerateFirstResult()
    {
        // Nạp môn xong là tự xếp, không cần bấm
        WaitUntil(() => Timetables.Count == 3);
        _generator.CallCount.Should().Be(1);
    }

    private static void WaitUntil(Func<bool> condition) =>
        SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(10)).Should().BeTrue();

    public void Dispose()
    {
        OnUi(() =>
        {
            _vm.Dispose();
            _context.Dispose();
        });
    }

    /// <summary>Mỗi nhóm của môn đầu tiên thành một thời khóa biểu</summary>
    private sealed class FakeGenerator : ITimetableGeneratorService
    {
        public int CallCount;
        public bool BlockNextCall;
        public volatile bool BlockedTokenCancelled;

        public IObservable<TimetableGenerationResult> Generate(
            IEnumerable<IReadOnlyList<SectionChoice>> sets, ScheduleGenerationOptions? options = null)
        {
            var timetables = (sets.FirstOrDefault() ?? [])
                .Select(x => new RawTimetableData([x]) { Score = 1.0 / x.Section.Key })
                .ToList();
            var block = BlockNextCall;
            BlockNextCall = false;
            Interlocked.Increment(ref CallCount);
            return Observable.Create<TimetableGenerationResult>(observer =>
            {
                if (block) BlockedTokenCancelled = options!.CancellationToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(5));
                observer.OnNext(new TimetableGenerationResult(timetables, block));
                observer.OnCompleted();
                return () => { };
            });
        }
    }
}
