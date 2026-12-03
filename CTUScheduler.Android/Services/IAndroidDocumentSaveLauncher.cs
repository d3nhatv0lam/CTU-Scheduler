using System.Threading;
using System.Threading.Tasks;
using AndroidUri = global::Android.Net.Uri;

namespace CTUScheduler.Android.Services;

public interface IAndroidDocumentSaveLauncher
{
    Task<AndroidUri?> CreateDocumentAsync(
        string suggestedFileName,
        string mimeType,
        CancellationToken ct = default);
}
