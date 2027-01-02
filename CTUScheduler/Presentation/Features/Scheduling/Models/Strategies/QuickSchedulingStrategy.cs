using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;

public class QuickSchedulingStrategy(IViewModelFactory factory, PlannedCourseLoader courseLoader)
    : PlannedCourseSchedulingStrategyBase(factory, courseLoader)
{
    public override string Name => nameof(QuickSchedulingStrategy);
    public override int StartStepIndex => 1;
}
