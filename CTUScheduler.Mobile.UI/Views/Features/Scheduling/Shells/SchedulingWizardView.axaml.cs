using System;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Windows.Input;
using Avalonia.Interactivity;
using CTUScheduler.Presentation.Features.Scheduling.Shared.Interfaces;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling.Shells;

public partial class SchedulingWizardView : ReactiveUserControl<SchedulingWizardViewModel>
{
    private readonly IBackNavigationCoordinator? _backNavigationCoordinator;
    private bool _isLoading;
    private int _stepsCount;

    public SchedulingWizardView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            this.WhenAnyValue(x => x.ViewModel)
                .Select(vm => vm is null ? Observable.Return(false) : vm.IsLoading)
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(isLoading =>
                {
                    _isLoading = isLoading;
                    UpdateOverlayStates();
                })
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel)
                .Select(vm => vm is null
                    ? Observable.Return<(IWizardStep[], IWizardStep?)>(([], null))
                    : vm.WhenAnyValue(v => v.StepsVM, v => v.CurrentWizardStep))
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(state => UpdateStep(state.Item1, state.Item2))
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel!.CurrentWizardStep)
                .Select(step => step is TimetableSchedulerViewModel scheduler
                    ? scheduler.WhenAnyValue(x => x.PaginationTimeTableViewModel.SelectedItemCount)
                        .Select(count => count > 0 ? $"Lưu {count} lịch" : "Chọn lịch để lưu")
                    : Observable.Return("Xong"))
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(text => PrimaryActionText.Text = text)
                .DisposeWith(disposables);

            if (_backNavigationCoordinator is not null)
            {
                _backNavigationCoordinator
                    .RegisterHandler(200, HandleWizardBack)
                    .DisposeWith(disposables);
            }
        });
    }

    [ActivatorUtilitiesConstructor]
    public SchedulingWizardView(IBackNavigationCoordinator backNavigationCoordinator) : this()
    {
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);
        _backNavigationCoordinator = backNavigationCoordinator;
    }

    private void UpdateStep(IWizardStep[] steps, IWizardStep? currentStep)
    {
        _stepsCount = steps.Length;

        WizardTopBar.Title = currentStep is FindCourseViewModel ? "Thêm môn" : "Lập thời khóa biểu";
        // Màn xếp lịch là màn chính, rời khỏi nó bằng nút đóng
        WizardTopBar.ShowBackButton = currentStep is FindCourseViewModel;
        PrimaryActionBar.IsVisible = currentStep is not null;

        UpdateOverlayStates();
    }

    private void UpdateOverlayStates()
    {
        LoadingOverlay.IsVisible = _isLoading;
        StepsErrorPanel.IsVisible = !_isLoading && _stepsCount == 0 && ViewModel is not null;
    }

    private void OnCloseWizardClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.HostScreen is SchedulingDialogViewModel dialogVm &&
            ((ICommand)dialogVm.CloseDialogCommand).CanExecute(null))
        {
            dialogVm.CloseDialogCommand.Execute().Subscribe();
        }
    }

    private bool HandleWizardBack()
    {
        if (ViewModel is not { IsAddingFromScheduler: true } vm)
            return false;

        if (!((ICommand)vm.NavigateBackCommand).CanExecute(null))
            return false;

        vm.NavigateBackCommand.Execute().Subscribe();
        return true;
    }
}
