using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Desktop.UI.Views.Features.TimetableRefactor;

public partial class TimetableView : ReactiveUserControl<TimetableViewModel>
{
    public TimetableView()
    {
        InitializeComponent();
    }
}