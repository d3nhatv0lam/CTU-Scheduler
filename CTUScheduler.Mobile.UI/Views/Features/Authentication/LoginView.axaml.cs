using System;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Avalonia.Input;
using Avalonia.Interactivity;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using Material.Icons;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Authentication;

public partial class LoginView : ReactiveUserControl<LoginViewModel>
{
    public LoginView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            if (ViewModel is not { } vm)
                return;

            vm.SignInCommand.IsExecuting
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(isExecuting =>
                {
                    SignInIdleText.IsVisible = !isExecuting;
                    SignInLoadingPanel.IsVisible = isExecuting;
                })
                .DisposeWith(disposables);

            Observable.CombineLatest(
                    vm.LoadTeachingPlanCommand.IsExecuting,
                    vm.WhenAnyValue(x => x.IsLoadedTeachingPlan),
                    (isExecuting, isLoaded) => (isExecuting, isLoaded))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(state =>
                {
                    TeachingPlanLoadingRow.IsVisible = state.isExecuting;
                    ReloadTeachingPlanButton.IsVisible = !state.isExecuting && !state.isLoaded;
                })
                .DisposeWith(disposables);
        });
    }

    private void OnTogglePasswordVisibilityClick(object? sender, RoutedEventArgs e)
    {
        bool reveal = !PasswordTextBox.RevealPassword;
        PasswordTextBox.RevealPassword = reveal;
        RevealPasswordIcon.Kind = reveal ? MaterialIconKind.EyeOffOutline : MaterialIconKind.EyeOutline;
    }

    private void OnUserNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        PasswordTextBox.Focus();
    }

    private async void OnPasswordKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || ViewModel is not { } vm)
            return;

        e.Handled = true;

        bool canExecute = await vm.SignInCommand.CanExecute.FirstAsync();
        if (canExecute)
        {
            vm.SignInCommand.Execute().Subscribe();
        }
    }
}
