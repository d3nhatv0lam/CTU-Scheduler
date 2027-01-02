using System;
using System.Text.Json;
using System.Threading;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.Abstractions;
using CTUScheduler.Core.Networking;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.AppServices.Services.CtuSessions;

public sealed class CtuSessionStore : StateStore<CtuSession>, ICtuSessionStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { IgnoreReadOnlyProperties = true };

    private readonly ILogger<CtuSessionStore> _logger;
    private readonly ISecureStorage? _secureStorage;
    private readonly Lock _storageGate = new();

    public CtuSessionStore(ILogger<CtuSessionStore> logger, ISecureStorage? secureStorage = null) : base(logger)
    {
        _logger = logger;
        _secureStorage = secureStorage;
    }

    public override void Update(CtuSession value)
    {
        base.Update(value);
        PersistCurrent();
    }

    public override void Clear()
    {
        base.Clear();
        PersistCurrent();
    }

    public bool TryRestore()
    {
        if (_secureStorage is null) return false;

        try
        {
            var json = _secureStorage.Read();
            if (string.IsNullOrEmpty(json)) return false;

            var session = JsonSerializer.Deserialize<CtuSession>(json, SerializerOptions);
            if (session?.Dkmh is { Profile: not null, IsExpired: false } && !string.IsNullOrEmpty(session.Dkmh.AccessToken))
            {
                base.Update(session);
                return true;
            }

            _logger.LogInformation("Phiên đã lưu hết hạn hoặc không hợp lệ.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không đọc được phiên đã lưu.");
        }

        TryDeleteStored();
        return false;
    }

    // Ghi theo Current bên trong lock để Update và Clear chạy song song vẫn hội tụ về trạng thái mới nhất
    private void PersistCurrent()
    {
        if (_secureStorage is null) return;

        lock (_storageGate)
        {
            if (Current is not { } session)
            {
                TryDeleteStored();
                return;
            }

            try
            {
                _secureStorage.Write(JsonSerializer.Serialize(session, SerializerOptions));
            }
            catch (Exception ex)
            {
                // Không để lại phiên cũ (có thể của tài khoản khác) khi ghi phiên mới thất bại
                _logger.LogError(ex, "Không lưu được phiên đăng nhập. Lần mở app sau sẽ phải đăng nhập lại.");
                TryDeleteStored();
            }
        }
    }

    private void TryDeleteStored()
    {
        try
        {
            _secureStorage?.Delete();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không xoá được phiên đã lưu.");
        }
    }
}
