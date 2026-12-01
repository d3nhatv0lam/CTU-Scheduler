using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Presentation.Shells.MainShell.Views;

public partial class MainShellView : ReactiveUserControl<MainShellViewModel>
{
    public MainShellView()
    {
        InitializeComponent();
    }
}
