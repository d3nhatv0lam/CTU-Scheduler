using ReactiveUI.Avalonia;
using CTUScheduler.Presentation.Features.Contact.ViewModels;

namespace CTUScheduler.Desktop.UI.Views.Features.Contact;

public partial class ContactView : ReactiveUserControl<ContactViewModel>
{
    public ContactView()
    {
        InitializeComponent();
    }
}
