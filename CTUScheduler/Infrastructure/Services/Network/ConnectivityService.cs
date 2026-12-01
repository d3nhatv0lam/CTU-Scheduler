using System;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Infrastructure.Services.Network;

public class ConnectivityService : IConnectivityService, IDisposable
{
    private const string PRIMARY_URI = "https://connectivitycheck.gstatic.com/generate_204";
    // HTTPS endpoint required because Android/iOS block cleartext HTTP probes by default.
    private const string BACKUP_URI = "https://captive.apple.com/hotspot-detect.html";

    private readonly CompositeDisposable _disposables = new();
    private readonly ILogger<ConnectivityService> _logger;
    private readonly BehaviorSubject<bool> _internetSubject;
    private readonly BehaviorSubject<bool> _isPausedSubject;
    private readonly HttpClient _httpClient;
    private readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(5);

    public IObservable<bool> IsInternetAvailable { get; }
    public bool HasInternetAccess => _internetSubject.Value;

    public ConnectivityService(ILogger<ConnectivityService> logger, IScheduler? scheduler = null)
    {
        _logger = logger;
        var schedulerUsed = scheduler ?? Scheduler.Default;

        var handler = new SocketsHttpHandler()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(15),
        };


        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(3)
        };

        // trạng thái đầu tiên là hỏi hệ điều hành
        _internetSubject = new BehaviorSubject<bool>(NetworkInterface.GetIsNetworkAvailable());
        _isPausedSubject = new BehaviorSubject<bool>(false);
        IsInternetAvailable = _internetSubject.AsObservable();

        var networkChangeStream = Observable
            .FromEventPattern<NetworkAvailabilityChangedEventHandler, NetworkAvailabilityEventArgs>(
                h => NetworkChange.NetworkAvailabilityChanged += h,
                h => NetworkChange.NetworkAvailabilityChanged -= h
            )
            .Throttle(TimeSpan.FromMilliseconds(500), schedulerUsed)
            .Select(_ => Unit.Default);

        var timerStream = Observable.Interval(_checkInterval, schedulerUsed)
            .Select(_ => Unit.Default);

        _isPausedSubject
            .DistinctUntilChanged()
            .Select(isPaused => isPaused
                ? Observable.Empty<Unit>()
                : networkChangeStream
                    .Merge(timerStream)
                    .StartWith(Unit.Default))
            .Switch()
            .ObserveOn(schedulerUsed)
            .Select(_ => Observable.FromAsync(ct => CheckInternetAccessAsync(ct))
                .Catch((Exception ex) =>
                {
                    _logger.LogWarning(ex, "Failed to check internet connectivity");
                    return Observable.Return(false);
                }))
            .Switch()
            .DistinctUntilChanged()
            .Subscribe(isConnected =>
            {
                _internetSubject.OnNext(isConnected);
                _logger.LogInformation($"Internet status changed to {isConnected}");
            }, ex =>
            {
                _logger.LogCritical(ex, "ConnectivityService CRASHED - Timer stopped!");
                _internetSubject.OnNext(false);
            })
            .DisposeWith(_disposables);

        _isPausedSubject.DisposeWith(_disposables);
        _internetSubject.DisposeWith(_disposables);
        _httpClient.DisposeWith(_disposables);
    }

    public void Pause()
    {
        if (_disposables.IsDisposed) return;
        _isPausedSubject.OnNext(true);
    }

    public void Resume()
    {
        if (_disposables.IsDisposed) return;
        _isPausedSubject.OnNext(false);
    }

    public Task<bool> CheckInternetAccessAsync()
    {
        return CheckInternetAccessAsync(CancellationToken.None);
    }

    private async Task<bool> CheckInternetAccessAsync(CancellationToken token)
    {
        // hỏi hệ điều hành trước
        if (!NetworkInterface.GetIsNetworkAvailable())
            return false;

        // có thì ping thử xem có mạng thật không?
        if (await ProbeUrl(PRIMARY_URI, HttpStatusCode.NoContent, token))
        {
            return true;
        }

        // BACKUP_URI này trả về 200 OK
        return await ProbeUrl(BACKUP_URI, HttpStatusCode.OK, token);
    }

    private async Task<bool> ProbeUrl(string url, HttpStatusCode expectedCode, CancellationToken token)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Head, url);

            using var timeoutCts = new CancellationTokenSource(2000);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, timeoutCts.Token);

            using var response =
                await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linkedCts.Token);
            return response.StatusCode == expectedCode;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _logger.LogInformation("Connectivity service disposed!");
    }
}