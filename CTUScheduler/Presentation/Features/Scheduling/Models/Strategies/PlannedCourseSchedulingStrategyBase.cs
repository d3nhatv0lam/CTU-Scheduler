using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;

public abstract class PlannedCourseSchedulingStrategyBase(IViewModelFactory factory, PlannedCourseLoader courseLoader)
    : SchedulingStrategy(factory)
{
    public override async Task<IWizardStep[]> CreateStepsAsync(
        SchedulingWizardContext context,
        CompositeDisposable disposables,
        CancellationToken cancellationToken = default)
    {
        await courseLoader.LoadAsync(context, cancellationToken);

        var step1 = Factory.Create<FindCourseViewModel, SchedulingWizardContext>(context)
            .DisposeWith(disposables);
        var step2 = Factory.Create<TimetableSchedulerViewModel, SchedulingWizardContext>(context)
            .DisposeWith(disposables);

        return [step1, step2];
    }
}
