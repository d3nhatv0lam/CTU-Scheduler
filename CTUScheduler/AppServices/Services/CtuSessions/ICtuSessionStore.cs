using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Networking;

namespace CTUScheduler.AppServices.Services.CtuSessions;

public interface ICtuSessionStore : ICtuSessionAccessor, IStateStore<CtuSession>
{
    /// <summary>Nạp lại phiên đã lưu trên thiết bị nếu JWT còn hạn.</summary>
    bool TryRestore();
}