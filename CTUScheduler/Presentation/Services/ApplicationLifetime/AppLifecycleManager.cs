using System;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Presentation.Services.ApplicationLifetime;

public class AppLifecycleManager : IAppLifecycleService, IAppLifecycleController, IDisposable
{
    private readonly ILogger<AppLifecycleManager> _logger;
    public event Action? ShutdownRequested;
    private readonly CancellationTokenSource _startedCts = new();
    private readonly CancellationTokenSource _stoppingCts = new();
    private readonly CancellationTokenSource _stoppedCts = new();

    public CancellationToken ApplicationStarted => _startedCts.Token;
    public CancellationToken ApplicationStopping => _stoppingCts.Token;
    public CancellationToken ApplicationStopped => _stoppedCts.Token;
    public virtual bool CanRestart => false;

    public AppLifecycleManager(ILogger<AppLifecycleManager> logger)
    {
        _logger = logger;
    }

    public void NotifyStarted()
    {
        if (!_startedCts.IsCancellationRequested)
            _startedCts.Cancel();
    }

    public void NotifyStopping()
    {
        if (!_stoppingCts.IsCancellationRequested)
            _stoppingCts.Cancel();
    }

    public void NotifyStopped()
    {
        if (!_stoppedCts.IsCancellationRequested)
            _stoppedCts.Cancel();
    }

    public virtual void Shutdown() => ShutdownRequested?.Invoke();

    public virtual void Restart()
    {
        _logger.LogWarning("Application restart is not supported on this platform.");
    }

    public void Dispose()
    {
        _startedCts.Dispose();
        _stoppingCts.Dispose();
        _stoppedCts.Dispose();
    }
}