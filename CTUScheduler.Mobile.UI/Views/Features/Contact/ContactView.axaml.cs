using System;
using Avalonia.Interactivity;
using CTUScheduler.Mobile.UI.Controls;
using CTUScheduler.Presentation.Features.Contact.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Contact;

public partial class ContactView : ReactiveUserControl<ContactViewModel>
{
    public ContactView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public ContactView(IBackNavigationCoordinator backNavigationCoordinator) : this()
    {
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);
        TermsSheet.BackNavigationCoordinator = backNavigationCoordinator;
    }

    private void OnOpenTermsSheetClick(object? sender, RoutedEventArgs e)
    {
        TermsSheet.Open();
    }
}
