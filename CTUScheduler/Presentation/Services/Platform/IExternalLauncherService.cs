using System.Threading.Tasks;

namespace CTUScheduler.Presentation.Services.Platform;

public interface IExternalLauncherService
{
    Task<bool> OpenUrlAsync(string url);
    Task<bool> OpenFileAsync(string filePath);
}
