using System.Reactive.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableManager;

public partial class TimetableManagerView : ReactiveUserControl<TimetableManagerViewModel>
{
    private const string SelectionModeClass = "selection-mode";
    private bool _isSelectionMode;

    public TimetableManagerView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public TimetableManagerView(IBackNavigationCoordinator? backNavigationCoordinator = null) : this()
    {
        if (backNavigationCoordinator is not null)
        {
            ActionsSheet.BackNavigationCoordinator = backNavigationCoordinator;
        }
    }

    private void OnToggleSelectionModeClick(object? sender, RoutedEventArgs e)
    {
        _isSelectionMode = !_isSelectionMode;
        Classes.Set(SelectionModeClass, _isSelectionMode);
        ToggleSelectButton.Classes.Set("active", _isSelectionMode);
        ToggleSelectText.Text = _isSelectionMode ? "Xong" : "Chọn";

        if (!_isSelectionMode && ViewModel is { } vm)
        {
            foreach (var layout in vm.TimetableLayouts)
            {
                layout.IsSelected = false;
            }
        }
    }

    private void OnOpenActionsSheetClick(object? sender, RoutedEventArgs e)
    {
        ActionsSheet.Open();
    }

    private void OnActionSheetItemClick(object? sender, RoutedEventArgs e)
    {
        ActionsSheet.Close();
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
