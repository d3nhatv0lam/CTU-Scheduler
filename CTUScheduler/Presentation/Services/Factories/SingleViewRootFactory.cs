using System;
using Avalonia.Controls;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using ReactiveUI;

namespace CTUScheduler.Presentation.Services.Factories;

public sealed class SingleViewRootFactory : IRootViewFactory
{
    private readonly IViewLocator _viewLocator;
    private readonly MainViewModel _mainViewModel;

    public SingleViewRootFactory(IViewLocator viewLocator, MainViewModel mainViewModel)
    {
        _viewLocator = viewLocator;
        _mainViewModel = mainViewModel;
    }

    public Control CreateRootView()
    {
        if (_viewLocator.ResolveView(_mainViewModel) is not Control control)
        {
            throw new InvalidOperationException($"No view registered for {nameof(MainViewModel)}.");
        }

        control.DataContext = _mainViewModel;
        return control;
    }
}
