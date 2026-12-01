using CTUScheduler.Presentation.Shells.MainShell.ViewModels;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Desktop.UI.Views.Shells.MainShell;

public partial class MainShellView : ReactiveUserControl<MainShellViewModel>
{
    public MainShellView()
    {
        InitializeComponent();
    }
}
