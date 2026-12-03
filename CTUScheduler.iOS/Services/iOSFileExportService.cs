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
            using var buffer = new MemoryStream();
            await writeContentAsync(buffer);
            ct.ThrowIfCancellationRequested();

            var fullPath = BuildTempExportPath(descriptor.SuggestedFileName);
            EnsureDirectoryExists(fullPath);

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

    private static string BuildTempExportPath(string suggestedFileName) =>
        Path.Combine(Path.GetTempPath(), "exports", suggestedFileName);

    private static void EnsureDirectoryExists(string fullPath)
    {
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }
}
