using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSettingService;

namespace CTUScheduler.AppServices.Services;

public sealed class AppBootstrapService : IAppBootstrapService
{
    private readonly IUserSettingService _userSettingService;

    public AppBootstrapService(IUserSettingService userSettingService)
    {
        _userSettingService = userSettingService;
    }

    public Task InitializeAsync(CancellationToken ct = default)
    {
        return _userSettingService.InitializeAsync(ct);
    }
}
