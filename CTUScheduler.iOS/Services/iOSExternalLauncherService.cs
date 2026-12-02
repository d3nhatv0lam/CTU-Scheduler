using System.IO;
using System.Threading.Tasks;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.iOS.Services;

public sealed class iOSExternalLauncherService : AvaloniaExternalLauncherService
{
    private readonly ILogger<iOSExternalLauncherService> _logger;

    public iOSExternalLauncherService(
        IViewContextService viewContextService,
        ILogger<iOSExternalLauncherService> logger)
        : base(viewContextService, logger)
    {
        _logger = logger;
    }

    public override Task<bool> OpenFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return Task.FromResult(false);

        if (!File.Exists(filePath) && !Directory.Exists(filePath))
        {
            _logger.LogWarning("Cannot open missing local path: {FilePath}", filePath);
            return Task.FromResult(false);
        }

        return iOSActivityShareHelper.ShareFileAsync(filePath, _logger);
    }
}
