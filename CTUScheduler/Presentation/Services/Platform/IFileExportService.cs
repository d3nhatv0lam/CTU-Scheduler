using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared.Results;

namespace CTUScheduler.Presentation.Services.Platform;

public interface IFileExportService
{
    Task<OperationResult<string>> ExportExcelAsync(
        string suggestedFileName,
        Func<Stream, Task> writeWorkbookAsync,
        CancellationToken ct = default);

    Task<OperationResult> ExportImageAsync(
        string suggestedFileName,
        byte[] pngBytes,
        CancellationToken ct = default);

    Task<OperationResult> ExportJsonAsync(
        string suggestedFileName,
        Func<Stream, Task> writeJsonAsync,
        CancellationToken ct = default);
}
