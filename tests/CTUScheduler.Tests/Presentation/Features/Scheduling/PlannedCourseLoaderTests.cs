using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public class PlannedCourseLoaderTests
{
    private readonly ICourseCatalogService _catalog = Substitute.For<ICourseCatalogService>();
    private readonly ICourseRegistrationService _registration = Substitute.For<ICourseRegistrationService>();
    private readonly IPlannedCourseStore _store = Substitute.For<IPlannedCourseStore>();
    private readonly PlannedCourseLoader _loader;

    public PlannedCourseLoaderTests()
    {
        _loader = new PlannedCourseLoader(_catalog, _registration, _store, NullLogger<PlannedCourseLoader>.Instance);
    }

    [Fact]
    public async Task LoadAsync_WhenCourseIsNotReturned_ReportsItAsMissing()
    {
        _store.Current.Returns([Planned("CT101"), Planned("CT102")]);
        CatalogReturns(null, "CT101");
        using var context = new SchedulingWizardContext();

        await _loader.LoadAsync(context);

        context.MissingCourseCodes.Should().Equal("CT102");
        context.LoadWarnings.Should().ContainSingle().Which.Should().Contain("CT102");
        context.LoadedCourseCount.Should().Be(1);
        context.TotalCourseCount.Should().Be(2);
        context.SeatsUpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task LoadAsync_WhenBatchAbortsMidway_KeepsCoursesAlreadyLoaded()
    {
        _store.Current.Returns([Planned("CT101"), Planned("CT102")]);
        CatalogReturns(new BatchFetchAbortedException("lỗi", kind: OperationFailureReason.System), "CT101");
        using var context = new SchedulingWizardContext();

        await _loader.LoadAsync(context);

        context.CourseBlueprints.Items.Should().ContainSingle().Which.CoreCourse.Code.Should().Be("CT101");
        context.MissingCourseCodes.Should().Equal("CT102");
    }

    [Fact]
    public async Task LoadAsync_WhenSessionExpired_Throws()
    {
        _store.Current.Returns([Planned("CT101")]);
        CatalogReturns(new BatchFetchAbortedException("hết hạn", kind: OperationFailureReason.Unauthorized));
        using var context = new SchedulingWizardContext();

        var act = () => _loader.LoadAsync(context);

        (await act.Should().ThrowAsync<BatchFetchAbortedException>())
            .Which.Kind.Should().Be(OperationFailureReason.Unauthorized);
    }

    [Fact]
    public async Task LoadAsync_WhenPlanWasNeverLoaded_RefreshesItFirst()
    {
        IReadOnlyList<PlannedCourse>? plan = null;
        _store.Current.Returns(_ => plan);
        _registration.RefreshPlannedCourseAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            plan = [Planned("CT101")];
            return OperationResult.Success();
        });
        CatalogReturns(null, "CT101");
        using var context = new SchedulingWizardContext();

        await _loader.LoadAsync(context);

        context.CourseBlueprints.Count.Should().Be(1);
    }

    [Fact]
    public async Task LoadAsync_WhenPlanCannotBeLoaded_ThrowsWithReason()
    {
        _store.Current.Returns((IReadOnlyList<PlannedCourse>?)null);
        _registration.RefreshPlannedCourseAsync(Arg.Any<CancellationToken>())
            .Returns(OperationResult.Failed("mất mạng", kind: OperationFailureReason.Network));
        using var context = new SchedulingWizardContext();

        var act = () => _loader.LoadAsync(context);

        (await act.Should().ThrowAsync<BatchFetchAbortedException>())
            .Which.Kind.Should().Be(OperationFailureReason.Network);
    }

    [Fact]
    public async Task RetryMissingAsync_RequestsOnlyMissingCourses()
    {
        _store.Current.Returns([Planned("CT101"), Planned("CT102")]);
        CatalogReturns(null, "CT101");
        using var context = new SchedulingWizardContext();
        await _loader.LoadAsync(context);
        var requested = CatalogReturns(null, "CT102");

        await _loader.RetryMissingAsync(context);

        requested().Should().Equal("CT102");
        context.MissingCourseCodes.Should().BeEmpty();
        context.CourseBlueprints.Items.Select(x => x.CoreCourse.Code).Should().Equal("CT101", "CT102");
    }

    private Func<IReadOnlyList<string>> CatalogReturns(Exception? failure, params string[] codes)
    {
        IReadOnlyList<string> requested = [];
        _catalog.FetchCoursesBatchAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<int?>(), Arg.Any<int?>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                requested = call.Arg<IEnumerable<string>>().ToList();
                return Stream(failure, codes);
            });
        return () => requested;
    }

    private static async IAsyncEnumerable<Course> Stream(Exception? failure, string[] codes)
    {
        foreach (var code in codes)
        {
            await Task.Yield();
            yield return new Course(code, code, 3, 30, 0,
                [new CourseSection(false, 1, code, "01", "GV", "", 40, 10, [])]);
        }

        if (failure is not null) throw failure;
    }

    private static PlannedCourse Planned(string code) => new(code, code, 3, null, null, null, null, false);
}
