using System.Collections.Generic;
using System.Reactive.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using CTUScheduler.Mobile.UI.Controls;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Grades;

public partial class GradesView : ReactiveUserControl<GradesViewModel>
{
    public static IReadOnlyList<string> GradeTabs { get; } = ["Biểu đồ", "Bảng điểm"];

    public static readonly FuncValueConverter<int, bool> IsChartsTabConverter =
        new(index => index == 0);

    public static readonly FuncValueConverter<int, bool> IsTranscriptTabConverter =
        new(index => index == 1);

    public GradesView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public GradesView(IBackNavigationCoordinator? backNavigationCoordinator = null) : this()
    {
        if (backNavigationCoordinator is not null)
        {
            SetValue(AdaptiveSheet.BackNavigationCoordinatorProperty, backNavigationCoordinator);
        }
    }

    private async void OnRefreshRequested(object? sender, RefreshRequestedEventArgs e)
    {
        var deferral = e.GetDeferral();
        try
        {
            if (ViewModel is { } vm && ((ICommand)vm.ReloadGradesCommand).CanExecute(null))
            {
                await vm.ReloadGradesCommand.Execute().ToTask();
            }
        }
        catch
        {
            // Errors are surfaced by GradesViewModel.OnSyncFailed
        }
        finally
        {
            deferral.Complete();
        }
    }
}
