using System;
using System.Diagnostics;
using System.Linq;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Desktop.Services;

public sealed class DesktopAppLifecycleManager : AppLifecycleManager
{
    private readonly ILogger<DesktopAppLifecycleManager> _logger;

    public override bool CanRestart => true;

    public DesktopAppLifecycleManager(ILogger<DesktopAppLifecycleManager> logger)
        : base(logger)
    {
        _logger = logger;
    }

    public override void Restart()
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath))
            {
                exePath = Environment.GetCommandLineArgs().FirstOrDefault();
            }

            if (!string.IsNullOrEmpty(exePath))
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true,
                    WorkingDirectory = AppContext.BaseDirectory
                };

                Process.Start(startInfo);
            }
            else
            {
                _logger.LogWarning("Không thể xác định đường dẫn thực thi để khởi động lại ứng dụng.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xảy ra khi cố gắng khởi động lại ứng dụng.");
        }
        finally
        {
            Shutdown();
        }
    }
}
