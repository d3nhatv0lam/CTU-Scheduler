using System;
using System.IO;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Helpers;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Desktop.Services;

public sealed class DesktopExternalLauncherService : AvaloniaExternalLauncherService
{
    private readonly ILogger<DesktopExternalLauncherService> _logger;

    public DesktopExternalLauncherService(
        IViewContextService viewContextService,
        ILogger<DesktopExternalLauncherService> logger)
        : base(viewContextService, logger)
    {
        _logger = logger;
    }

    public override async Task<bool> OpenUrlAsync(string url)
    {
        if (await base.OpenUrlAsync(url))
            return true;

        if (!Uri.TryCreate(url, UriKind.Absolute, out _))
            return false;

        try
        {
            ProcessHelper.OpenUrl(url);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to open URL with Desktop shell: {Url}", url);
            return false;
        }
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

        try
        {
            ProcessHelper.OpenUrl(filePath);
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to open local path: {FilePath}", filePath);
            return Task.FromResult(false);
        }
    }
}
