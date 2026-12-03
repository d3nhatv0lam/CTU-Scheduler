using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Presentation.Services.ApplicationStartup;

public sealed class AppStartup : IAppStartup
{
    private readonly IRootViewFactory _rootViewFactory;
    private readonly IConnectivityService _connectivityService;
    private readonly ISessionHeartbeatService _sessionHeartbeatService;
    private readonly ICtuSessionAccessor _ctuSessionAccessor;
    private IActivatableLifetime? _hookedActivatableLifetime;

    public AppStartup(
        IRootViewFactory rootViewFactory,
        IConnectivityService connectivityService,
        ISessionHeartbeatService sessionHeartbeatService,
        ICtuSessionAccessor ctuSessionAccessor)
    {
        _rootViewFactory = rootViewFactory;
        _connectivityService = connectivityService;
        _sessionHeartbeatService = sessionHeartbeatService;
        _ctuSessionAccessor = ctuSessionAccessor;
    }

    public void Initialize(IApplicationLifetime lifetime)
    {
        if (lifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = _rootViewFactory.CreateRootView();
        }

        HookActivatableLifetime();
    }

    private void HookActivatableLifetime()
    {
        var activatableLifetime = Application.Current?.TryGetFeature(typeof(IActivatableLifetime)) as IActivatableLifetime;
        if (activatableLifetime is null || ReferenceEquals(_hookedActivatableLifetime, activatableLifetime))
            return;

        if (_hookedActivatableLifetime is not null)
        {
            _hookedActivatableLifetime.Activated -= OnApplicationActivated;
            _hookedActivatableLifetime.Deactivated -= OnApplicationDeactivated;
        }

        _hookedActivatableLifetime = activatableLifetime;
        activatableLifetime.Activated += OnApplicationActivated;
        activatableLifetime.Deactivated += OnApplicationDeactivated;
    }

    private void OnApplicationActivated(object? sender, ActivatedEventArgs e)
    {
        _connectivityService.Resume();
        if (_ctuSessionAccessor.Current is not null)
        {
            _sessionHeartbeatService.Start();
        }
    }

    private void OnApplicationDeactivated(object? sender, ActivatedEventArgs e)
    {
        _connectivityService.Pause();
        _sessionHeartbeatService.Stop();
    }
}
