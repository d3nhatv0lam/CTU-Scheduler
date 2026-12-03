using System;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared.Results;

namespace CTUScheduler.AppServices.Abstractions;

public static class FileExportServiceExtensions
{
    public static Task<OperationResult<string>> ExportImageAsync(
        this IFileExportService fileExportService,
        string suggestedFileName,
        byte[] pngBytes,
        FileExportMode mode = FileExportMode.Share,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(fileExportService);
        ArgumentNullException.ThrowIfNull(pngBytes);

        var descriptor = FileExportDescriptor.Png(suggestedFileName);
        return fileExportService.ExportAsync(
            descriptor,
            stream => stream.WriteAsync(pngBytes, ct).AsTask(),
            mode,
            ct);
    }
}
