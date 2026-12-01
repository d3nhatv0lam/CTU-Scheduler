using ReactiveUI.Avalonia;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;

namespace CTUScheduler.Desktop.UI.Views.Features.Scheduling.Steps;

public partial class TimetableSchedulerView : ReactiveUserControl<TimetableSchedulerViewModel>
{
    public TimetableSchedulerView()
    {
        InitializeComponent();
    }
}