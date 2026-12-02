using System.Reactive.Linq;
using Avalonia.Controls;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableManager;

public partial class TimetableManagerView : ReactiveUserControl<TimetableManagerViewModel>
{
    public TimetableManagerView()
    {
        InitializeComponent();
    }

    // Async void is required by Avalonia RefreshContainer.RefreshRequested event signature.
    private async void OnRefreshRequested(object? sender, RefreshRequestedEventArgs e)
    {
        var deferral = e.GetDeferral();
        try
        {
            if (ViewModel is not { } vm)
                return;

            bool canExecute = await vm.ReloadAllTimetableCommand.CanExecute.Take(1);
            if (canExecute)
            {
                await vm.ReloadAllTimetableCommand.Execute();
            }
        }
        finally
        {
            deferral.Complete();
        }
    }
}
