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
                    ? Observable.Return<(int, IWizardStep[], IWizardStep?)>((0, [], null))
                    : vm.WhenAnyValue(v => v.CurrentStepIndex, v => v.StepsVM, v => v.CurrentWizardStep))
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(state => UpdateHeaderProgress(state.Item1, state.Item2, state.Item3))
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

    private void UpdateHeaderProgress(int stepIndex, IWizardStep[] steps, IWizardStep? currentStep)
    {
        _stepsCount = steps.Length;

        WizardTopBar.Title = currentStep switch
        {
            FindCourseViewModel => "Chọn học phần",
            TimetableSchedulerViewModel => "Sắp xếp thời khóa biểu",
            _ => "Lập thời khóa biểu"
        };

        if (steps.Length > 0)
        {
            int current = Math.Clamp(stepIndex + 1, 1, steps.Length);
            WizardTopBar.Subtitle = $"Bước {current} / {steps.Length}";
            StepProgressBar.Maximum = steps.Length;
            StepProgressBar.Value = current;
        }
        else
        {
            WizardTopBar.Subtitle = _isLoading ? "Đang tải..." : "Chưa có dữ liệu bước";
            StepProgressBar.Maximum = 1;
            StepProgressBar.Value = 0;
        }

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
        if (ViewModel is not { CurrentStepIndex: > 0 } vm)
            return false;

        if (!((ICommand)vm.NavigateBackCommand).CanExecute(null))
            return false;

        vm.NavigateBackCommand.Execute().Subscribe();
        return true;
    }
}
