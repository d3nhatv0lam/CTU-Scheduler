using ReactiveUI.Avalonia;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;

namespace CTUScheduler.Desktop.UI.Views.Features.Scheduling.Shells;

public partial class SchedulingWizardView : ReactiveUserControl<SchedulingWizardViewModel>
{
    public SchedulingWizardView()
    {
        InitializeComponent();
    }
}