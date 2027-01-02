using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.ScheduleService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ReactiveUI;
using Xunit;
using static CTUScheduler.Tests.ReactiveUiTestSetup;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public class SchedulingCourseSectionsTests
{
    [Fact]
    public void TogglingSection_ChangesScheduledSections()
    {
        using var blueprint = Blueprint("CT101", 1, (1, 10), (2, 0));
        using var vm = CourseViewModel(blueprint);
        vm.SkippedFullSectionCount.Should().Be(1);

        vm.Sections[1].IsSelected = true;

        vm.Item.Sections.Select(x => x.Group).Should().Equal("1", "2");
        vm.SkippedFullSectionCount.Should().Be(0);

        vm.Sections[0].IsSelected = false;

        vm.Item.Sections.Select(x => x.Group).Should().Equal("2");
        vm.HasOnlyFullSections.Should().BeTrue();
    }

    [Fact]
    public void Summary_DescribesSectionsAndRegisteredGroup()
    {
        using var open = Blueprint("CT101", 1, (1, 10), (2, 0));
        using var openVm = CourseViewModel(open);
        using var registered = Blueprint("CT102", 1, "1", (1, 0), (2, 0));
        using var registeredVm = CourseViewModel(registered);

        openVm.Summary.Should().Be("Xếp 1/2 nhóm · 1 nhóm hết chỗ");
        registeredVm.Summary.Should().Be("Giữ nhóm 1 đã đăng ký, bấm để đổi");

        openVm.Sections[1].IsSelected = true;

        openVm.Summary.Should().Be("Xếp cả 2 nhóm");
    }

    [Fact]
    public void LastSection_CannotBeUnselected()
    {
        using var blueprint = Blueprint("CT101", 1, (1, 10), (2, 5));
        using var vm = CourseViewModel(blueprint);
        vm.Sections[0].IsEnabled.Should().BeFalse();

        vm.Sections[0].IsSelected = false;

        vm.Sections[0].IsSelected.Should().BeTrue();
        vm.Item.Sections.Should().ContainSingle();
    }

    [Fact]
    public void RegisteredGroupWithoutSeats_IsNotReportedAsFull()
    {
        using var blueprint = Blueprint("CT101", 1, "1", (1, 0), (2, 0));
        using var vm = CourseViewModel(blueprint);

        vm.HasOnlyFullSections.Should().BeFalse();
        vm.SkippedFullSectionCount.Should().Be(0);
    }

    [Fact]
    public void TogglingSection_KeepsReplacementChoice()
    {
        using var context = new SchedulingWizardContext();
        using var vm = Scheduler(context);
        var (main, alternative) = AddMainAndAlternative(context, vm);

        OnUi(() =>
        {
            main.Sections[1].IsSelected = true;
            alternative.Sections[1].IsSelected = true;
        });

        alternative.SelectedReplacement.Should().BeSameAs(main);
        var groups = vm.SchedulingCourseCoordinatorVM.GetGroupedCourses();
        groups.Should().ContainSingle().Which.Select(x => (x.Code, x.Sections.Count))
            .Should().Equal(("CT101", 2), ("CT102", 2));
    }

    [Fact]
    public void RemovingMainCourse_TurnsItsAlternativeBackIntoMain()
    {
        using var context = new SchedulingWizardContext();
        using var vm = Scheduler(context);
        var (main, alternative) = AddMainAndAlternative(context, vm);

        OnUi(() => { vm.RemoveCourseCommand.Execute(main).Subscribe(); });

        WaitUntil(() => vm.SchedulingCourseCoordinatorVM.SchedulingCourses.Count == 1 && alternative.IsMainCourse);
        vm.SchedulingCourseCoordinatorVM.GetGroupedCourses()
            .Should().ContainSingle().Which.Should().ContainSingle().Which.Code.Should().Be("CT102");
    }

    [Fact]
    public void AlternativeWithoutTarget_IsStillScheduled()
    {
        using var context = new SchedulingWizardContext();
        using var vm = Scheduler(context);
        var (_, alternative) = AddMainAndAlternative(context, vm);

        OnUi(() => { alternative.SelectedReplacement = null; });

        vm.SchedulingCourseCoordinatorVM.GetGroupedCourses().Should().HaveCount(2);
    }

    [Fact]
    public void AddingCoursesFromScheduler_ReturnsToSchedulerOnBack()
    {
        using var context = new SchedulingWizardContext();
        using var scheduler = Scheduler(context);
        var strategy = new StepsStrategy([Substitute.For<IWizardStep>(), scheduler]);
        using var wizard = OnUi(() => new SchedulingWizardViewModel(
            Substitute.For<IScreen>(), strategy, Substitute.For<INavigationRegionManager>(),
            Substitute.For<IUserInteractionService>(), NullLogger<SchedulingWizardViewModel>.Instance));
        OnUi(() => { wizard.LoadStepsCommand.Execute().Subscribe(); });
        WaitUntil(() => wizard.CurrentWizardStep == scheduler && !scheduler.IsAddingCourses);

        OnUi(() => { scheduler.AddCourseCommand.Execute().Subscribe(); });
        WaitUntil(() => wizard.CurrentStepIndex == 0 && scheduler.IsAddingCourses);

        OnUi(() => { wizard.NavigateBackCommand.Execute().Subscribe(); });
        WaitUntil(() => wizard.CurrentWizardStep == scheduler && !scheduler.IsAddingCourses);
    }

    private sealed class StepsStrategy(IWizardStep[] steps) : SchedulingStrategy(Substitute.For<IViewModelFactory>())
    {
        public override string Name => nameof(StepsStrategy);
        public override int StartStepIndex => 1;

        public override Task<IWizardStep[]> CreateStepsAsync(
            SchedulingWizardContext context, CompositeDisposable disposables, CancellationToken cancellationToken = default) =>
            Task.FromResult(steps);
    }

    private static (SchedulingCourseViewModel Main, SchedulingCourseViewModel Alternative) AddMainAndAlternative(
        SchedulingWizardContext context, TimetableSchedulerViewModel vm)
    {
        OnUi(() => context.CourseBlueprints.Edit(list =>
        {
            list.Add(Blueprint("CT101", 1, (1, 10), (2, 5)));
            list.Add(Blueprint("CT102", 1, (1, 10), (2, 5)));
        }));
        var courses = vm.SchedulingCourseCoordinatorVM.SchedulingCourses;
        WaitUntil(() => courses.Count == 2);
        return OnUi(() =>
        {
            courses[1].IsMainCourse = false;
            courses[1].SelectedReplacement = courses[0];
            return (courses[0], courses[1]);
        });
    }

    private static void WaitUntil(Func<bool> condition) =>
        SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(5)).Should().BeTrue();

    private static SchedulingCourseViewModel CourseViewModel(CourseBlueprint blueprint) =>
        new(blueprint, NullLogger<SchedulingCourseViewModel>.Instance);

    private static CourseBlueprint Blueprint(string code, int selectedCount, params (int Group, int Seats)[] sections) =>
        Blueprint(code, selectedCount, null, sections);

    private static CourseBlueprint Blueprint(
        string code, int selectedCount, string? registeredGroup, params (int Group, int Seats)[] sections)
    {
        var all = sections
            .Select(x => new CourseSection(false, x.Group, code, x.Group.ToString(), "GV", "", 40, x.Seats, []))
            .ToList();
        return new CourseBlueprint(new Course(code, code, 3, 30, 0, all), all.Take(selectedCount))
        {
            RegisteredGroup = registeredGroup
        };
    }

    private static TimetableSchedulerViewModel Scheduler(SchedulingWizardContext context)
    {
        var profileQuery = Substitute.For<IProfileQueryService>();
        profileQuery.ProfileUsageState.Returns(Observable.Return(new ProfileUsageState(0, 5)));

        return new TimetableSchedulerViewModel(
            context,
            Substitute.For<IScheduleRegistrationService>(),
            Substitute.For<ITimetableGeneratorService>(),
            Substitute.For<IUserSessionService>(),
            Substitute.For<ICtuSessionAccessor>(),
            Substitute.For<IUserInteractionService>(),
            profileQuery,
            Substitute.For<IViewModelFactory>(),
            new PlannedCourseLoader(
                Substitute.For<ICourseCatalogService>(), Substitute.For<ICourseRegistrationService>(),
                Substitute.For<IPlannedCourseStore>(), NullLogger<PlannedCourseLoader>.Instance),
            NullLoggerFactory.Instance);
    }
}
