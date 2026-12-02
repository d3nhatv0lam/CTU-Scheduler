using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Shared.Dialogs;

public partial class ConfirmDialogView : ReactiveUserControl<ConfirmDialogViewModel>
{
    public ConfirmDialogView()
    {
        InitializeComponent();
    }
}
