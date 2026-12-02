using System;
using System.Threading;

namespace CTUScheduler.Presentation.Services.ApplicationLifetime;

public interface IAppLifecycleService
{
    public CancellationToken ApplicationStarted { get; }
    public CancellationToken ApplicationStopping { get; }
    public CancellationToken ApplicationStopped { get; }
    public bool CanRestart { get; }
    public void Shutdown();
    public void Restart();
}