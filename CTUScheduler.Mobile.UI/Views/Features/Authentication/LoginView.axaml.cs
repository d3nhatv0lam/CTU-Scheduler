using System;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Input;
using Avalonia.Interactivity;
using CTUScheduler.Mobile.UI.Helpers;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Services.Theme;
using Material.Icons;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Authentication;

public partial class LoginView : ReactiveUserControl<LoginViewModel>
{
    private readonly IThemeService? _themeService;
    private bool _isPasswordRevealed;

    public LoginView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            _isPasswordRevealed = false;
            ApplyPasswordVisibility();
            UpdateThemeToggleIcon();

            if (Application.Current is { } app)
            {
                Observable.FromEvent<EventHandler, EventArgs>(
                        h => (_, e) => h(e),
                        h => app.ActualThemeVariantChanged += h,
                        h => app.ActualThemeVariantChanged -= h)
                    .ObserveOn(RxSchedulers.MainThreadScheduler)
                    .Subscribe(_ => UpdateThemeToggleIcon())
                    .DisposeWith(disposables);
            }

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

    [ActivatorUtilitiesConstructor]
    public LoginView(IThemeService themeService) : this()
    {
        ArgumentNullException.ThrowIfNull(themeService);
        _themeService = themeService;
    }

    private void OnToggleThemeClick(object? sender, RoutedEventArgs e)
    {
        ThemeSegmentedPickerHelper.CycleLightDark(_themeService);
        UpdateThemeToggleIcon();
    }

    private void UpdateThemeToggleIcon()
    {
        ThemeToggleIcon.Kind = ThemeSegmentedPickerHelper.IsDarkActive()
            ? MaterialIconKind.WhiteBalanceSunny
            : MaterialIconKind.WeatherNight;
    }

    private void OnTogglePasswordVisibilityClick(object? sender, RoutedEventArgs e)
    {
        _isPasswordRevealed = !_isPasswordRevealed;
        ApplyPasswordVisibility();
    }

    private void ApplyPasswordVisibility()
    {
        PasswordTextBox.PasswordChar = _isPasswordRevealed ? '\0' : '*';
        RevealPasswordIcon.Kind = _isPasswordRevealed
            ? MaterialIconKind.EyeOffOutline
            : MaterialIconKind.EyeOutline;
        AutomationProperties.SetName(
            RevealPasswordButton,
            _isPasswordRevealed ? "Ẩn mật khẩu" : "Hiện mật khẩu");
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
