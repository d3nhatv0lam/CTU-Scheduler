using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Desktop.UI.Views.Features.Scheduling.Shells;

public partial class SchedulingDialogView : ReactiveUserControl<SchedulingDialogViewModel>
{
    public SchedulingDialogView()
    {
        InitializeComponent();
    }
}