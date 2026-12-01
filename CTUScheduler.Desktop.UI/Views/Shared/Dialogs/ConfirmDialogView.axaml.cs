using ReactiveUI.Avalonia;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;

namespace CTUScheduler.Desktop.UI.Views.Shared.Dialogs
{
    public partial class ConfirmDialogView : ReactiveUserControl<ConfirmDialogViewModel>
    {
        public ConfirmDialogView()
        {
            InitializeComponent();
        }
    }
}