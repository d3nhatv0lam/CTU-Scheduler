using Avalonia.Controls;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;
using CTUScheduler.Presentation.Shells.AppShell.Views;

namespace CTUScheduler.Presentation.Services.Factories;

public sealed class SingleViewRootFactory : IRootViewFactory
{
    private readonly MainViewModel _mainViewModel;

    public SingleViewRootFactory(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
    }

    public Control CreateRootView()
    {
        return new SingleView
        {
            DataContext = _mainViewModel
        };
    }
}
