using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Reactive;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Core.Networking;
using CTUScheduler.Infrastructure.Sites.CTU.Abstractions;
using CTUScheduler.Infrastructure.Sites.CTU.Models.Auth;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.AppServices.Services.CtuSessions;

public class SessionCoordinator : ISessionCoordinator
{
    private readonly IAuthClient _authClient;
    private readonly ICtuSessionStore _sessionStore;
    private readonly ISessionHeartbeatService _heartbeatService;
    private readonly Lazy<IEnumerable<ICleanup>> _cleanupServices;
    private readonly Lazy<IEnumerable<ICleanupAsync>> _asyncCleanupServices;
    private readonly ILogger<SessionCoordinator> _logger;

    private readonly SemaphoreSlim _sessionLock = new(1, 1);
    private readonly SemaphoreSlim _logoutSemaphore = new SemaphoreSlim(1, 1);
    private readonly Subject<Unit> _sessionExpiredSubject = new();

    public IObservable<Unit> SessionExpired => _sessionExpiredSubject;

    public SessionCoordinator(
        IAuthClient authClient,
        ICtuSessionStore sessionStore,
        ISessionHeartbeatService heartbeatService,
        Lazy<IEnumerable<ICleanup>> cleanupServices,
        Lazy<IEnumerable<ICleanupAsync>> asyncCleanupServices,
        ILogger<SessionCoordinator> logger)
    {
        _authClient = authClient;
        _sessionStore = sessionStore;
        _heartbeatService = heartbeatService;
        _cleanupServices = cleanupServices;
        _asyncCleanupServices = asyncCleanupServices;
        _logger = logger;

        _heartbeatService.SessionExpired.Subscribe(async _ =>
        {
            _logger.LogWarning("Nhận được tín hiệu hết hạn phiên từ Heartbeat ngầm. Tiến hành dọn dẹp hệ thống...");
            await EndSessionAsync();
        });
    }

    public async Task<OperationResult> StartSessionAsync(string username, string password,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return OperationResult.Failed("Tên đăng nhập và mật khẩu không được để trống", "Auth.Validation",
                kind: OperationFailureReason.Validation);
        try
        {
            var ctuStatus = await _authClient.PingAuthServerAsync(cancellationToken: ct);

            switch (ctuStatus)
            {
                case AuthServerStatus.CaptchaBlocked:
                    return OperationResult.Failed("Kẹt Captcha, hãy bật vpn hoặc đổi mạng",
                        "Auth.CaptchaRequired",
                        kind: OperationFailureReason.Forbidden);
                case AuthServerStatus.Maintenance:
                    return OperationResult.Failed("Máy chủ CTU đang bảo trì",
                        "Auth.Maintenance",
                        kind: OperationFailureReason.ServiceUnavailable);
                case AuthServerStatus.Unreachable:
                    return OperationResult.Failed("Không thể kết nối đến máy chủ CTU",
                        "Auth.Unreachable",
                        kind: OperationFailureReason.Network);
            }

            var session = await _authClient.AuthenticateAsync(username, password, ct);
            _sessionStore.Update(session);
            _heartbeatService.Start();
            _logger.LogInformation("Logged in successfully!");
            return OperationResult.Success();
        }
        catch (InvalidCredentialsException ex)
        {
            return OperationResult.Failed(ex.Message, "Auth.Validation", kind: OperationFailureReason.Validation);
        }
        catch (CaptchaBlockedException ex)
        {
            _logger.LogWarning(ex, "Đăng nhập bị chặn bởi Captcha CTU.");
            return OperationResult.Failed(ex.Message, "Auth.CaptchaRequired",
                kind: OperationFailureReason.Forbidden);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed to login");
            return OperationResult.Failed(ex.Message, "Auth.HandshakeFailed",
                kind: OperationFailureReason.Unauthorized);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to login");
            return OperationResult.Failed("Kết nối tới máy chủ CTU thất bại. Vui lòng kiểm tra lại mạng hoặc VPN.",
                "Auth.NetworkError", kind: OperationFailureReason.Network);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(ex, "Login operation timed out (HttpClient Timeout).");
            return OperationResult.Failed(
                "Quá thời gian kết nối tới máy chủ trường (Timeout). Vui lòng kiểm tra lại VPN hoặc mạng.",
                "Auth.Timeout",
                kind: OperationFailureReason.Network
            );
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogWarning(ex, "Login operation was canceled by the user.");
            return OperationResult.Failed(
                "Yêu cầu đăng nhập đã bị hủy bỏ.",
                "Auth.Canceled", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during login");
            return OperationResult.FromException(ex, "Lỗi đăng nhập không xác định", "Auth.Unexpected",
                OperationFailureReason.System);
        }
    }

    public bool TryRestoreSession()
    {
        if (!_sessionStore.TryRestore()) return false;

        _heartbeatService.Start();
        _logger.LogInformation("Đã khôi phục phiên đăng nhập lưu trên thiết bị.");
        return true;
    }

    public async Task<CtuSession?> RefreshSessionAsync(CtuSession expiredSession, CancellationToken ct)
    {
        var current = _sessionStore.Current;

        // Tránh chạy lại nếu session đã được xoá (đã logout)
        if (current is null) return null;

        await _sessionLock.WaitAsync(ct);
        try
        {
            // lấy current lại vì đa luồng có thể đã thay đổi ở luồng khác
            current = _sessionStore.Current;
            if (current is null) return null;

            if (current != expiredSession && !current.IsExpired)
            {
                _logger.LogInformation(
                    "Phiên làm việc đã được khôi phục bởi một tác vụ khác trước đó. Sử dụng phiên mới.");
                return current;
            }

            // chưa được refresh, tiến hành Re-Auth
            _logger.LogWarning("Bắt đầu tiến trình khôi phục phiên ngầm tập trung...");
            var refreshedSession = await _authClient.TrySilentReAuthAsync(expiredSession, ct);

            if (refreshedSession is not null)
            {
                // Đăng xuất không chờ _sessionLock nên phiên có thể đã bị xoá hoặc thay bằng phiên khác trong lúc await
                if (!ReferenceEquals(_sessionStore.Current, current))
                {
                    _logger.LogInformation("Phiên đã thay đổi trong lúc khôi phục. Bỏ qua kết quả Re-Auth.");
                    return null;
                }

                _logger.LogInformation("Khôi phục phiên ngầm tập trung thành công!");
                _sessionStore.Update(refreshedSession);
                return refreshedSession;
            }
            else
            {
                // Re-Auth thất bại: Lấy trạng thái mới nhất sau khi await (vì trong lúc await có thể đã có logout ở luồng khác)
                // có thể bị gọi EndSession vì nó không lock chung
                var latestCurrent = _sessionStore.Current;
                if (latestCurrent is null)
                {
                    return null;
                }

                if (latestCurrent.IsExpired)
                {
                    _logger.LogError("Yêu cầu Re-Auth bị server từ chối và phiên chính đã hết hạn. Đăng xuất...");
                    await EndSessionAsync();
                }
                else
                {
                    // Nếu phiên chính (JWT) vẫn sống khỏe mạnh, ta chỉ âm thầm vô hiệu hóa HTQL
                    if (expiredSession.Htql is null) return null;

                    _logger.LogWarning(
                        "Không thể khôi phục phân hệ HtqlSession. Vô hiệu hóa phân hệ này nhưng giữ trạng thái đăng nhập JWT.");
                    ClearHtqlSession(expiredSession.Htql);
                }

                return null;
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Tiến trình khôi phục phiên ngầm bị hủy do timeout mạng.");
            throw; // Ném ra để luồng gọi phân biệt được lỗi kết nối mạng (bảo lưu phiên) và bị server từ chối thực tế (logout)
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi không xác định trong tiến trình khôi phục phiên ngầm tập trung.");
            throw;
        }
        finally
        {
            _sessionLock.Release();
        }
    }

    public void InvalidateHtqlSession(HtqlSession failedSession)
    {
        ArgumentNullException.ThrowIfNull(failedSession);

        _sessionLock.Wait();
        try
        {
            ClearHtqlSession(failedSession);
        }
        finally
        {
            _sessionLock.Release();
        }
    }

    // Chỉ gọi khi đang giữ _sessionLock (SemaphoreSlim không cho phép cùng một luồng chờ lại)
    private void ClearHtqlSession(HtqlSession failedSession)
    {
        var current = _sessionStore.Current;
        // Chỉ vô hiệu hóa nếu phân hệ HTQL hiện tại trùng khớp với đối tượng báo lỗi lúc phát sinh
        if (current is null || current.Htql?.InstanceId != failedSession.InstanceId) return;

        _sessionStore.Update(current with { Htql = null });
        _logger.LogWarning("Đã vô hiệu hóa phân hệ HtqlSession do mất phiên hoặc lỗi kết nối thực tế.");
    }

    public async Task EndSessionAsync()
    {
        await _logoutSemaphore.WaitAsync();
        try
        {
            if (_sessionStore.Current is null) return;

            _heartbeatService.Stop();

            foreach (var cleanup in _cleanupServices.Value)
            {
                try
                {
                    cleanup.Cleanup();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to cleanup");
                }
            }

            foreach (var asyncCleanup in _asyncCleanupServices.Value)
            {
                try
                {
                    await asyncCleanup.CleanupAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to cleanupAsync");
                }
            }

            _sessionExpiredSubject.OnNext(Unit.Default);
            _logger.LogInformation("Logged out! Session data cleared.");
        }
        finally
        {
            _logoutSemaphore.Release();
        }
    }
}