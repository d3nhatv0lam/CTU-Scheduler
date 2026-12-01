using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Core.Models.Update;

namespace CTUScheduler.Infrastructure.Services.Update;

public sealed class AssemblyVersionUpdateService : IUpdateService
{
    public bool IsInstalled => false;

    public string CurrentVersion
    {
        get
        {
            var asm = Assembly.GetEntryAssembly() ?? typeof(AssemblyVersionUpdateService).Assembly;
            var infoVer = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(infoVer))
            {
                return infoVer.Split('+')[0];
            }

            return asm.GetName().Version?.ToString(3) ?? "1.0.0-beta";
        }
    }

    public Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(UpdateCheckResult.NoUpdate(CurrentVersion));
    }

    public Task DownloadUpdatesAsync(Action<int>? onProgress = null, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public void ApplyUpdatesAndRestart()
    {
    }
}
