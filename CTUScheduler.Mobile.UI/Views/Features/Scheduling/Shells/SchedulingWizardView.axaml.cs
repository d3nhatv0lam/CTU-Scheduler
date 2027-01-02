using System;
using System.Reactive.Disposables.Fluent;
using System.Windows.Input;
using Avalonia.Interactivity;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling.Shells;

public partial class SchedulingWizardView : ReactiveUserControl<SchedulingWizardViewModel>
{
    private readonly IBackNavigationCoordinator? _backNavigationCoordinator;

    public SchedulingWizardView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            this.WhenAnyValue(x => x.ViewModel!.IsAddingCourses)
                .Subscribe(isAdding => WizardTopBar.Title = isAdding ? "Thêm môn" : "Lập thời khóa biểu")
                .DisposeWith(disposables);

            _backNavigationCoordinator?
                .RegisterHandler(200, HandleWizardBack)
                .DisposeWith(disposables);
        });
    }

    [ActivatorUtilitiesConstructor]
    public SchedulingWizardView(IBackNavigationCoordinator backNavigationCoordinator) : this()
    {
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);
        _backNavigationCoordinator = backNavigationCoordinator;
    }

    private void OnCloseWizardClick(object? sender, RoutedEventArgs e) => RequestClose();

    private bool RequestClose()
    {
        if (ViewModel?.HostScreen is not SchedulingDialogViewModel dialogVm)
            return false;

        // Đang hỏi lại thì không mở thêm hộp hỏi thứ hai
        if (((ICommand)dialogVm.CloseDialogCommand).CanExecute(null))
            dialogVm.CloseDialogCommand.Execute().Subscribe();

        return true;
    }

    // Nút Back của máy cũng phải hỏi lại khi chưa lưu, không được đóng thẳng
    private bool HandleWizardBack()
    {
        if (ViewModel is not { IsAddingCourses: true } vm)
            return RequestClose();

        vm.NavigateBackCommand.Execute().Subscribe();
        return true;
    }
}
