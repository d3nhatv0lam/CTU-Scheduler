using System;
using System.Collections.Generic;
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
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;
using static CTUScheduler.Tests.ReactiveUiTestSetup;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public class KeepRegisteredSchedulingStrategyTests
{
    [Fact]
    public void StartStepIndex_MatchesExpectedWizardEntrySteps()
    {
        // Arrange
        var factory = Substitute.For<IViewModelFactory>();
        var catalog = Substitute.For<ICourseCatalogService>();
        var store = Substitute.For<IPlannedCourseStore>();

        // Act
        var keepRegistered = new KeepRegisteredSchedulingStrategy(factory, CreateLoader(catalog, store));
        var quick = new QuickSchedulingStrategy(factory, CreateLoader(catalog, store));

        // Assert
        keepRegistered.StartStepIndex.Should().Be(0);
        quick.StartStepIndex.Should().Be(1);
    }

    [Fact]
    public async Task CreateStepsAsync_FiltersShcvhtAndKeepsOnlyRegisteredGroupForRegisteredCourses()
    {
        // Arrange
        var store = Substitute.For<IPlannedCourseStore>();
        store.Current.Returns([
            CreatePlanned("SHCVHT", "01", isRegistered: true),
            CreatePlanned("CT101", "02", isRegistered: true),
            CreatePlanned("CT102", null, isRegistered: false)
        ]);

        var ct101s1 = CreateSection("CT101", "01", 10);
        var ct101s2 = CreateSection("CT101", "02", 0);
        var ct102s1 = CreateSection("CT102", "01", 0);
        var ct102s2 = CreateSection("CT102", "02", 15);

        IEnumerable<string>? fetchedCodes = null;
        var catalog = Substitute.For<ICourseCatalogService>();
        catalog.FetchCoursesBatchAsync(
                Arg.Do<IEnumerable<string>>(codes => fetchedCodes = codes.ToList()),
                Arg.Any<int?>(),
                Arg.Any<int?>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable([
                CreateCourse("CT101", [ct101s1, ct101s2]),
                CreateCourse("CT102", [ct102s1, ct102s2])
            ]));

        using var context = new SchedulingWizardContext();
        using var disposables = new CompositeDisposable();
        var factory = CreateStepViewModelFactory(context, catalog);
        var strategy = new KeepRegisteredSchedulingStrategy(factory, CreateLoader(catalog, store));

        // Act
        var steps = await strategy.CreateStepsAsync(context, disposables);

        // Assert
        steps.Should().HaveCount(2);
        fetchedCodes.Should().BeEquivalentTo(["CT101", "CT102"]);
        context.LoadWarnings.Should().BeEmpty();
        context.CourseBlueprints.Items.Should().HaveCount(2);

        var ct101Blueprint = context.CourseBlueprints.Items.Single(b => b.CoreCourse.Code == "CT101");
        OnUi(() => ct101Blueprint.Sections.ToList()).Should().ContainSingle().Which.Should().Be(ct101s2);

        var ct102Blueprint = context.CourseBlueprints.Items.Single(b => b.CoreCourse.Code == "CT102");
        OnUi(() => ct102Blueprint.Sections.ToList()).Should().BeEquivalentTo([ct102s2], "nhóm hết chỗ mặc định không được xếp");
    }

    [Fact]
    public async Task CreateStepsAsync_WhenRegisteredGroupsNotFound_FallsBackAndAddsSingleAggregatedWarning()
    {
        // Arrange
        var store = Substitute.For<IPlannedCourseStore>();
        store.Current.Returns([
            CreatePlanned("CT101", "99", isRegistered: true),
            CreatePlanned("CT102", "", isRegistered: true)
        ]);

        var ct101Sections = new[] { CreateSection("CT101", "01", 5), CreateSection("CT101", "02", 8) };
        var ct102Sections = new[] { CreateSection("CT102", "01", 3) };

        var catalog = Substitute.For<ICourseCatalogService>();
        catalog.FetchCoursesBatchAsync(
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<int?>(),
                Arg.Any<int?>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable([
                CreateCourse("CT101", ct101Sections),
                CreateCourse("CT102", ct102Sections)
            ]));

        using var context = new SchedulingWizardContext();
        using var disposables = new CompositeDisposable();
        var factory = CreateStepViewModelFactory(context, catalog);
        var strategy = new KeepRegisteredSchedulingStrategy(factory, CreateLoader(catalog, store));

        // Act
        await strategy.CreateStepsAsync(context, disposables);

        // Assert
        context.LoadWarnings.Should().ContainSingle()
            .Which.Should().Contain("CT101").And.Contain("CT102");
        OnUi(() => context.CourseBlueprints.Items.Single(b => b.CoreCourse.Code == "CT101").Sections.ToList())
            .Should().BeEquivalentTo(ct101Sections);
        OnUi(() => context.CourseBlueprints.Items.Single(b => b.CoreCourse.Code == "CT102").Sections.ToList())
            .Should().BeEquivalentTo(ct102Sections);
    }

    [Fact]
    public async Task CreateStepsAsync_WhenDuplicateCodesAndEmptySectionsExist_PrefersRegisteredAndSkipsEmpty()
    {
        // Arrange
        var store = Substitute.For<IPlannedCourseStore>();
        store.Current.Returns([
            CreatePlanned("ct101", null, isRegistered: false),
            CreatePlanned("CT101", "02", isRegistered: true),
            CreatePlanned("CT200", null, isRegistered: false)
        ]);

        var ct101s1 = CreateSection("CT101", "01", 10);
        var ct101s2 = CreateSection("CT101", "02", 5);

        var catalog = Substitute.For<ICourseCatalogService>();
        catalog.FetchCoursesBatchAsync(
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<int?>(),
                Arg.Any<int?>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable([
                CreateCourse("CT101", [ct101s1, ct101s2]),
                CreateCourse("CT200", [])
            ]));

        using var context = new SchedulingWizardContext();
        using var disposables = new CompositeDisposable();
        var factory = CreateStepViewModelFactory(context, catalog);
        var strategy = new KeepRegisteredSchedulingStrategy(factory, CreateLoader(catalog, store));

        // Act
        await strategy.CreateStepsAsync(context, disposables);

        // Assert
        context.CourseBlueprints.Items.Should().ContainSingle();
        context.LoadWarnings.Should().ContainSingle().Which.Should().Contain("CT200");
        context.CourseBlueprints.Items[0].CoreCourse.Code.Should().Be("CT101");
        OnUi(() => context.CourseBlueprints.Items[0].Sections.ToList()).Should().ContainSingle().Which.Should().Be(ct101s2);
    }

    [Fact]
    public async Task QuickSchedulingStrategy_ReadsFreshPlannedCoursesAfterStoreUpdate()
    {
        // Arrange
        var store = Substitute.For<IPlannedCourseStore>();
        store.Current.Returns([]);

        var catalog = Substitute.For<ICourseCatalogService>();
        var ct300Sections = new[] { CreateSection("CT300", "01", 10) };
        catalog.FetchCoursesBatchAsync(
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<int?>(),
                Arg.Any<int?>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable([CreateCourse("CT300", ct300Sections)]));

        using var context = new SchedulingWizardContext();
        using var disposables = new CompositeDisposable();
        var factory = CreateStepViewModelFactory(context, catalog);
        var quickStrategy = new QuickSchedulingStrategy(factory, CreateLoader(catalog, store));

        // Simulate store update AFTER strategy construction (e.g., Refresh button on SelectionView)
        store.Current.Returns([CreatePlanned("CT300", "01", isRegistered: false)]);

        // Act
        await quickStrategy.CreateStepsAsync(context, disposables);

        // Assert
        context.CourseBlueprints.Items.Should().ContainSingle()
            .Which.CoreCourse.Code.Should().Be("CT300");
    }

    private static PlannedCourseLoader CreateLoader(ICourseCatalogService catalog, IPlannedCourseStore store) =>
        new(catalog, Substitute.For<ICourseRegistrationService>(), store, NullLogger<PlannedCourseLoader>.Instance);

    private static IViewModelFactory CreateStepViewModelFactory(
        SchedulingWizardContext context,
        ICourseCatalogService catalogService)
    {
        var userInteraction = Substitute.For<IUserInteractionService>();
        var profileQuery = Substitute.For<IProfileQueryService>();
        profileQuery.ProfileUsageState.Returns(Observable.Return(new ProfileUsageState(0, 5)));

        var factory = Substitute.For<IViewModelFactory>();
        factory.Create(typeof(FindCourseViewModel), context)
            .Returns(_ => new FindCourseViewModel(
                context,
                catalogService,
                userInteraction,
                NullLogger<FindCourseViewModel>.Instance));

        factory.Create(typeof(TimetableSchedulerViewModel), context)
            .Returns(_ => new TimetableSchedulerViewModel(
                context,
                Substitute.For<IScheduleRegistrationService>(),
                Substitute.For<ITimetableGeneratorService>(),
                Substitute.For<IUserSessionService>(),
                Substitute.For<ICtuSessionAccessor>(),
                userInteraction,
                profileQuery,
                factory,
                new PlannedCourseLoader(
                Substitute.For<ICourseCatalogService>(), Substitute.For<ICourseRegistrationService>(),
                Substitute.For<IPlannedCourseStore>(), NullLogger<PlannedCourseLoader>.Instance),
            NullLoggerFactory.Instance));

        return factory;
    }

    private static async IAsyncEnumerable<Course> ToAsyncEnumerable(IEnumerable<Course> courses)
    {
        foreach (var course in courses)
        {
            yield return course;
            await Task.Yield();
        }
    }

    private static Course CreateCourse(string code, IReadOnlyList<CourseSection> sections) =>
        new(code, $"Course {code}", 3, 30, 15, sections);

    private static CourseSection CreateSection(string code, string group, int remainingStudents) =>
        new(false, group.GetHashCode(), code, group, "GV A", "a@ctu.edu.vn", 60, remainingStudents, []);

    private static PlannedCourse CreatePlanned(string code, string? group, bool isRegistered) =>
        new(code, $"Course {code}", 3, group, null, null, null, isRegistered);
}
