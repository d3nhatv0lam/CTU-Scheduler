using System;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableManager;

public partial class TimetableManagerView : ReactiveUserControl<TimetableManagerViewModel>
{
    private const string SelectionModeClass = "selection-mode";
    private readonly ILogger<TimetableManagerView>? _logger;
    private bool _isSelectionMode;

    public TimetableManagerView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public TimetableManagerView(
        IBackNavigationCoordinator backNavigationCoordinator,
        ILogger<TimetableManagerView> logger) : this()
    {
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
        ActionsSheet.BackNavigationCoordinator = backNavigationCoordinator;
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

    private void OnOpenActionsSheetClick(object? sender, RoutedEventArgs e) => ActionsSheet.Open();

    // Async void is required by Avalonia RoutedEventHandler signature.
    private async void OnReloadAllFromSheetClick(object? sender, RoutedEventArgs e) =>
        await ExecuteReloadAllAfterSheetCloseAsync();

    // Async void is required by Avalonia RoutedEventHandler signature.
    private async void OnLoadJsonFromSheetClick(object? sender, RoutedEventArgs e) =>
        await ExecuteLoadJsonAfterSheetCloseAsync();

    // Async void is required by Avalonia RoutedEventHandler signature.
    private async void OnSaveJsonFromSheetClick(object? sender, RoutedEventArgs e) =>
        await ExecuteSaveJsonAfterSheetCloseAsync();

    private async Task ExecuteReloadAllAfterSheetCloseAsync()
    {
        await ActionsSheet.CloseAsync();
        if (ViewModel is not { } vm)
            return;

        try
        {
            if (await vm.ReloadAllTimetableCommand.CanExecute.Take(1))
                await vm.ReloadAllTimetableCommand.Execute();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "ReloadAllTimetableCommand failed from mobile action sheet");
        }
    }

    private async Task ExecuteLoadJsonAfterSheetCloseAsync()
    {
        await ActionsSheet.CloseAsync();
        if (ViewModel is not { } vm)
            return;

        try
        {
            if (await vm.LoadScheduleCommand.CanExecute.Take(1))
                await vm.LoadScheduleCommand.Execute();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "LoadScheduleCommand failed from mobile action sheet");
        }
    }

    private async Task ExecuteSaveJsonAfterSheetCloseAsync()
    {
        await ActionsSheet.CloseAsync();
        if (ViewModel is not { } vm)
            return;

        try
        {
            if (await vm.ExportScheduleJsonCommand.CanExecute.Take(1))
                await vm.ExportScheduleJsonCommand.Execute();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "ExportScheduleJsonCommand failed from mobile action sheet");
        }
    }

    // Async void is required by Avalonia RefreshContainer.RefreshRequested event signature.
    private async void OnRefreshRequested(object? sender, RefreshRequestedEventArgs e)
    {
        var deferral = e.GetDeferral();
        try
        {
            if (ViewModel is not { } vm)
                return;

            if (await vm.ReloadAllTimetableCommand.CanExecute.Take(1))
                await vm.ReloadAllTimetableCommand.Execute();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Pull-to-refresh failed in TimetableManagerView");
        }
        finally
        {
            deferral.Complete();
        }
    }
}
