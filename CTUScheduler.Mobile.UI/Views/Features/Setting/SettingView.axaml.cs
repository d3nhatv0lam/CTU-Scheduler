using System;
using System.Reactive.Disposables.Fluent;
using CTUScheduler.Mobile.UI.Helpers;
using CTUScheduler.Presentation.Features.Setting.ViewModels;
using CTUScheduler.Presentation.Services.Theme;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Setting;

public partial class SettingView : ReactiveUserControl<SettingViewModel>
{
    private readonly IThemeService? _themeService;

    public SettingView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            ThemeSegmentedPickerHelper
                .Bind(ThemeSegmentedBar, _themeService)
                .DisposeWith(disposables);
        });
    }

    [ActivatorUtilitiesConstructor]
    public SettingView(IThemeService themeService) : this()
    {
        ArgumentNullException.ThrowIfNull(themeService);
        _themeService = themeService;
    }
}
