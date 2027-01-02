using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.ScheduleService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService;
using CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Timetable;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Features.Scheduling;

public class TimetableSchedulerViewModelTests
{
    [Fact]
    public async Task CancelGeneration_StopsGeneratorAndStillDeliversItsResult()
    {
        var started = new TaskCompletionSource();
        var generator = Substitute.For<ITimetableGeneratorService>();
        generator.Generate(Arg.Any<IEnumerable<IReadOnlyList<SectionChoice>>>(), Arg.Any<ScheduleGenerationOptions>())
            .Returns(call => Observable.Create<TimetableGenerationResult>(observer =>
            {
                var token = call.Arg<ScheduleGenerationOptions>().CancellationToken;
                started.SetResult();
                token.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
                observer.OnNext(new TimetableGenerationResult([], token.IsCancellationRequested));
                observer.OnCompleted();
                return () => { };
            }));
        using var context = new SchedulingWizardContext();
        using var vm = CreateViewModel(context, generator);

        var generation = vm.GenerateTimeTableCommand.Execute().ToTask();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        SpinWait.SpinUntil(() => ((ICommand)vm.CancelGenerationCommand).CanExecute(null), TimeSpan.FromSeconds(2))
            .Should().BeTrue("nút dừng phải bấm được khi đang xếp lịch");
        await vm.CancelGenerationCommand.Execute();
        var result = await generation.WaitAsync(TimeSpan.FromSeconds(10));

        result.IsPartial.Should().BeTrue();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task EmptyResult_ShowsNoValidTimetableOnlyWhenSearchFinished(bool isPartial, bool expected)
    {
        var generator = Substitute.For<ITimetableGeneratorService>();
        generator.Generate(Arg.Any<IEnumerable<IReadOnlyList<SectionChoice>>>(), Arg.Any<ScheduleGenerationOptions>())
            .Returns(Observable.Return(new TimetableGenerationResult([], isPartial)));
        using var context = new SchedulingWizardContext();
        using var vm = CreateViewModel(context, generator);

        await vm.GenerateTimeTableCommand.Execute();

        SpinWait.SpinUntil(() => vm.HasNoResults == expected, TimeSpan.FromSeconds(2)).Should().BeTrue();
    }

    private static TimetableSchedulerViewModel CreateViewModel(
        SchedulingWizardContext context, ITimetableGeneratorService generator)
    {
        var profileQuery = Substitute.For<IProfileQueryService>();
        profileQuery.ProfileUsageState.Returns(Observable.Return(new ProfileUsageState(0, 5)));

        return new TimetableSchedulerViewModel(
            context,
            Substitute.For<IScheduleRegistrationService>(),
            generator,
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
