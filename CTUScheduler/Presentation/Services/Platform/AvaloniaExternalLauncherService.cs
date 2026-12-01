using System;
using System.IO;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Helpers;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Presentation.Services.Platform;

public class AvaloniaExternalLauncherService : IExternalLauncherService
{
    private readonly IViewContextService _viewContextService;
    private readonly ILogger<AvaloniaExternalLauncherService> _logger;

    public AvaloniaExternalLauncherService(
        IViewContextService viewContextService,
        ILogger<AvaloniaExternalLauncherService> logger)
    {
        _viewContextService = viewContextService;
        _logger = logger;
    }

    public virtual async Task<bool> OpenUrlAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            _logger.LogWarning("Cannot open invalid URL: {Url}", url);
            return false;
        }

        try
        {
            var launcher = _viewContextService.CurrentTopLevel?.Launcher;
            if (launcher is not null)
            {
                return await launcher.LaunchUriAsync(uri);
            }

            if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                ProcessHelper.OpenUrl(url);
                return true;
            }

            _logger.LogWarning("No TopLevel launcher available to open URL: {Url}", url);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to open URL: {Url}", url);
            return false;
        }
    }

    public virtual Task<bool> OpenFileAsync(string filePath)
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
            // Phase 1A transition fallback for Desktop OS until Desktop Head overrides OpenFileAsync in Phase 1B.
            if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                ProcessHelper.OpenUrl(filePath);
                return Task.FromResult(true);
            }

            _logger.LogWarning("OpenFileAsync is not supported on this platform without a head-specific implementation: {FilePath}", filePath);
            return Task.FromResult(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to open local path: {FilePath}", filePath);
            return Task.FromResult(false);
        }
    }
}
