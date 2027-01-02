using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Strategies;

public class KeepRegisteredSchedulingStrategy(IViewModelFactory factory, PlannedCourseLoader courseLoader)
    : PlannedCourseSchedulingStrategyBase(factory, courseLoader)
{
    public override string Name => nameof(KeepRegisteredSchedulingStrategy);
    public override int StartStepIndex => 0;
}
