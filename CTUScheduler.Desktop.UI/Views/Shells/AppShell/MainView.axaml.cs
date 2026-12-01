using System.Reactive.Disposables.Fluent;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using ReactiveUI;
using ReactiveUI.Avalonia;
using Ursa.ReactiveUIExtension;

namespace CTUScheduler.Desktop.UI.Views.Shells.AppShell;

public partial class MainView : ReactiveUserControl<MainViewModel>
{
    public MainView()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, 
                x => x.Router, 
                x => x.RoutedViewHost.Router!)
                .DisposeWith(disposables);
        });
    }
}