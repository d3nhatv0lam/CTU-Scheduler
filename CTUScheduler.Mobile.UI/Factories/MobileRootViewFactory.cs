using System;
using Avalonia.Controls;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Mobile.UI.Views.Shells.AppShell;
using CTUScheduler.Presentation.Services.Factories;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;

namespace CTUScheduler.Mobile.UI.Factories;

public sealed class MobileRootViewFactory : IRootViewFactory
{
    private readonly MainViewModel _mainViewModel;
    private readonly IAppBootstrapService _bootstrapService;

    public MobileRootViewFactory(
        MainViewModel mainViewModel,
        IAppBootstrapService bootstrapService)
    {
        _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));
        _bootstrapService = bootstrapService ?? throw new ArgumentNullException(nameof(bootstrapService));
    }

    public Control CreateRootView() => new SingleView(_mainViewModel, _bootstrapService);
}
