using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using CTUScheduler.Mobile.UI.Controls;
using CTUScheduler.Mobile.UI.Services.Dialogs;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;
using Ursa.Controls.OverlayShared;

namespace CTUScheduler.Mobile.UI.Views.Shells.AppShell;

public partial class MainView : ReactiveUserControl<MainViewModel>
{
    private readonly IBackNavigationCoordinator? _backNavigationCoordinator;
    private readonly IMobileModalStackHost? _modalStackHost;

    public MainView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(
                    ViewModel,
                    x => x.Router,
                    x => x.RoutedViewHost.Router!)
                .DisposeWith(disposables);

            _modalStackHost?.AttachHost(FullScreenModalHost);
            Disposable.Create(() => _modalStackHost?.DetachHost(FullScreenModalHost))
                .DisposeWith(disposables);

            ViewModel?.Router.CurrentViewModel
                .Subscribe(vm =>
                {
                    if (vm is LoginViewModel)
                        _modalStackHost?.ClearAll();
                })
                .DisposeWith(disposables);

            if (_backNavigationCoordinator is not null)
            {
                _backNavigationCoordinator
                    .RegisterHandler(290, HandleTopModalBack)
                    .DisposeWith(disposables);

                _backNavigationCoordinator
                    .RegisterHandler(100, HandleRootRouterBack)
                    .DisposeWith(disposables);
            }
        });
    }

    [ActivatorUtilitiesConstructor]
    public MainView(
        IBackNavigationCoordinator backNavigationCoordinator,
        IMobileModalStackHost modalStackHost) : this()
    {
        ArgumentNullException.ThrowIfNull(backNavigationCoordinator);
        ArgumentNullException.ThrowIfNull(modalStackHost);

        _backNavigationCoordinator = backNavigationCoordinator;
        _modalStackHost = modalStackHost;
        SetValue(AdaptiveSheet.BackNavigationCoordinatorProperty, backNavigationCoordinator);
    }

    private bool HandleTopModalBack()
    {
        OverlayFeedbackElement? topOverlay = RootDialogHost.Children
            .OfType<OverlayFeedbackElement>()
            .LastOrDefault(static el => !el.IsClosed);

        if (topOverlay is null)
            return false;

        switch (topOverlay.DataContext)
        {
            case CrashReportViewModel { IsFatal: true }:
                return true;
            case ConfirmDialogViewModel confirm:
                confirm.Close(false);
                return true;
            case CrashReportViewModel crash:
                crash.Close();
                return true;
            default:
                topOverlay.Close();
                return true;
        }
    }

    private bool HandleRootRouterBack()
    {
        if (ViewModel is not { Router.NavigationStack.Count: > 1 } vm)
            return false;

        vm.Router.NavigateBack.Execute().Subscribe();
        return true;
    }
}
