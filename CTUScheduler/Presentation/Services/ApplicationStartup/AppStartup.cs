using Avalonia.Controls.ApplicationLifetimes;
using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Presentation.Services.ApplicationStartup;

public sealed class AppStartup : IAppStartup
{
    private readonly IRootViewFactory _rootViewFactory;

    public AppStartup(IRootViewFactory rootViewFactory)
    {
        _rootViewFactory = rootViewFactory;
    }

    public void Initialize(IApplicationLifetime lifetime)
    {
        if (lifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = _rootViewFactory.CreateRootView();
        }
    }
}
