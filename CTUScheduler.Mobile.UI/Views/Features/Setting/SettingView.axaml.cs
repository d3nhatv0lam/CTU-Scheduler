using System.Reactive.Disposables.Fluent;
using CTUScheduler.Mobile.UI.Helpers;
using CTUScheduler.Presentation.Features.Setting.ViewModels;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Setting;

public partial class SettingView : ReactiveUserControl<SettingViewModel>
{
    public SettingView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            ThemeSegmentedPickerHelper
                .Bind(ThemeSegmentedBar)
                .DisposeWith(disposables);
        });
    }
}
