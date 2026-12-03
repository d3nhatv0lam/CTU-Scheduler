using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Core.Models.Shared.Results;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.iOS.Services;

public sealed class iOSFileExportService : IFileExportService
{
    private static readonly TimeSpan StaleExportAge = TimeSpan.FromHours(24);
    private readonly ILogger<iOSFileExportService> _logger;

    public iOSFileExportService(ILogger<iOSFileExportService> logger)
    {
        _logger = logger;
    }

    public async Task<OperationResult<string>> ExportAsync(
        FileExportDescriptor descriptor,
        Func<Stream, Task> writeContentAsync,
        FileExportMode mode = FileExportMode.SaveAs,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(writeContentAsync);

        try
        {
            // shortcut: buffer into MemoryStream before writing temp file; stream directly if export payloads grow large.
            using var buffer = new MemoryStream();
            await writeContentAsync(buffer);
            ct.ThrowIfCancellationRequested();

            var fullPath = BuildTempExportPath(descriptor.SuggestedFileName);

            buffer.Position = 0;
            await using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await buffer.CopyToAsync(fileStream, ct);
            }

            if (mode == FileExportMode.Share)
            {
                if (!await iOSActivityShareHelper.ShareFileAsync(fullPath, _logger, ct))
                {
                    return OperationResult<string>.Failed("Không thể mở hộp thoại chia sẻ tệp trên thiết bị.");
                }

                return OperationResult<string>.Success(fullPath);
            }

            var (presented, savedPath) = await iOSActivityShareHelper.ExportDocumentAsync(fullPath, _logger, ct);
            if (!presented)
            {
                return OperationResult<string>.Failed("Không thể mở hộp thoại lưu tệp trên thiết bị.");
            }

            if (string.IsNullOrWhiteSpace(savedPath))
            {
                return OperationResult<string>.Failed("Lưu tệp đã bị hủy.", kind: OperationFailureReason.UserAction);
            }

            return OperationResult<string>.Success(savedPath);
        }
        catch (OperationCanceledException)
        {
            return OperationResult<string>.Failed("Xuất file đã bị hủy.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export file {FileName}", descriptor.SuggestedFileName);
            return OperationResult<string>.FromException(ex);
        }
    }

    private static string BuildTempExportPath(string suggestedFileName)
    {
        var exportsDir = Path.Combine(Path.GetTempPath(), "exports");
        Directory.CreateDirectory(exportsDir);
        CleanupStaleExports(exportsDir);

        var safeFileName = Path.GetFileName(suggestedFileName?.Trim() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName is "." or "..")
        {
            safeFileName = $"export_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
        }

        return Path.Combine(exportsDir, safeFileName);
    }

    private static void CleanupStaleExports(string exportsDir)
    {
        try
        {
            var cutoffUtc = DateTime.UtcNow - StaleExportAge;
            foreach (var file in Directory.EnumerateFiles(exportsDir))
            {
                try
                {
                    if (File.GetLastWriteTimeUtc(file) < cutoffUtc)
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                    // Ignore locked or already-removed temp files.
                }
            }
        }
        catch
        {
            // Temp cleanup is best-effort.
        }
    }
}
