using CTUScheduler.Presentation.Features.Grades.ViewModels;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Desktop.UI.Views.Features.Grades;

public partial class GradesView : ReactiveUserControl<GradesViewModel>
{
    public GradesView()
    {
        InitializeComponent();
    }
}
