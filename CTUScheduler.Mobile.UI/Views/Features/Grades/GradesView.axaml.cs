using System;
using System.Collections.Generic;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Threading;
using CTUScheduler.Mobile.UI.Controls;
using CTUScheduler.Mobile.UI.Views.Features.Grades.Components;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Grades;

public partial class GradesView : ReactiveUserControl<GradesViewModel>
{
    public static IReadOnlyList<string> GradeTabs { get; } = ["Biểu đồ", "Bảng điểm"];

    private GradeChartsView? _chartsView;
    private GradeTranscriptListView? _transcriptListView;
    private int _tabMountVersion;

    public GradesView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            Disposable.Create(() => _tabMountVersion++).DisposeWith(disposables);

            this.WhenAnyValue(
                    x => x.ViewModel!.IsInitialLoading,
                    x => x.ViewModel!.HasNoTranscriptData,
                    x => x.ViewModel!.SelectedTabIndex)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(state => ScheduleActiveTabMount(state.Item1, state.Item2, state.Item3))
                .DisposeWith(disposables);
        });
    }

    [ActivatorUtilitiesConstructor]
    public GradesView(IBackNavigationCoordinator? backNavigationCoordinator = null) : this()
    {
        if (backNavigationCoordinator is not null)
        {
            SetValue(AdaptiveSheet.BackNavigationCoordinatorProperty, backNavigationCoordinator);
        }
    }

    private void ScheduleActiveTabMount(bool isInitialLoading, bool hasNoTranscriptData, int tabIndex)
    {
        int version = ++_tabMountVersion;
        if (isInitialLoading || hasNoTranscriptData || ViewModel is null)
        {
            ActiveTabHost.Content = null;
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (version != _tabMountVersion || ViewModel is not { } vm)
                return;

            if (tabIndex == 1)
            {
                _transcriptListView ??= new GradeTranscriptListView();
                _transcriptListView.DataContext = vm.TranscriptListViewModel;
                ActiveTabHost.Content = _transcriptListView;
                return;
            }

            _chartsView ??= new GradeChartsView();
            _chartsView.DataContext = vm.ChartsViewModel;
            ActiveTabHost.Content = _chartsView;
        }, DispatcherPriority.Background);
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
