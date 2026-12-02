using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Services.Platform;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.iOS.Services;

public sealed class iOSFileExportService : IFileExportService
{
    private readonly ILogger<iOSFileExportService> _logger;

    public iOSFileExportService(ILogger<iOSFileExportService> logger)
    {
        _logger = logger;
    }

    public async Task<OperationResult<string>> ExportExcelAsync(
        string suggestedFileName,
        Func<Stream, Task> writeWorkbookAsync,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suggestedFileName);
        ArgumentNullException.ThrowIfNull(writeWorkbookAsync);

        try
        {
            using var buffer = new MemoryStream();
            await writeWorkbookAsync(buffer);
            ct.ThrowIfCancellationRequested();

            var fullPath = BuildTempExportPath(suggestedFileName);
            EnsureDirectoryExists(fullPath);

            buffer.Position = 0;
            await using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await buffer.CopyToAsync(fileStream, ct);
            }

            if (!await iOSActivityShareHelper.ShareFileAsync(fullPath, _logger, ct))
            {
                return OperationResult<string>.Failed("Không thể mở hộp thoại chia sẻ tệp trên thiết bị.");
            }

            return OperationResult<string>.Success(fullPath);
        }
        catch (OperationCanceledException)
        {
            return OperationResult<string>.Failed("Xuất file đã bị hủy.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export Excel file {FileName}", suggestedFileName);
            return OperationResult<string>.FromException(ex);
        }
    }

    public async Task<OperationResult> ExportImageAsync(
        string suggestedFileName,
        byte[] pngBytes,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suggestedFileName);
        ArgumentNullException.ThrowIfNull(pngBytes);

        try
        {
            var fullPath = BuildTempExportPath(suggestedFileName);
            EnsureDirectoryExists(fullPath);

            await File.WriteAllBytesAsync(fullPath, pngBytes, ct);

            if (!await iOSActivityShareHelper.ShareFileAsync(fullPath, _logger, ct))
            {
                return OperationResult.Failed("Không thể mở hộp thoại chia sẻ ảnh trên thiết bị.");
            }

            return OperationResult.Success();
        }
        catch (OperationCanceledException)
        {
            return OperationResult.Failed("Xuất ảnh đã bị hủy.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export image file {FileName}", suggestedFileName);
            return OperationResult.FromException(ex);
        }
    }

    public async Task<OperationResult> ExportJsonAsync(
        string suggestedFileName,
        Func<Stream, Task> writeJsonAsync,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suggestedFileName);
        ArgumentNullException.ThrowIfNull(writeJsonAsync);

        try
        {
            using var buffer = new MemoryStream();
            await writeJsonAsync(buffer);
            ct.ThrowIfCancellationRequested();

            var fullPath = BuildTempExportPath(suggestedFileName);
            EnsureDirectoryExists(fullPath);

            buffer.Position = 0;
            await using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await buffer.CopyToAsync(fileStream, ct);
            }

            if (!await iOSActivityShareHelper.ShareFileAsync(fullPath, _logger, ct))
            {
                return OperationResult.Failed("Không thể mở hộp thoại chia sẻ tệp trên thiết bị.");
            }

            return OperationResult.Success();
        }
        catch (OperationCanceledException)
        {
            return OperationResult.Failed("Xuất tệp JSON đã bị hủy.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export JSON file {FileName}", suggestedFileName);
            return OperationResult.FromException(ex);
        }
    }

    private static string BuildTempExportPath(string suggestedFileName)
    {
        var safeFileName = Path.GetFileName(suggestedFileName.Trim());
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            safeFileName = safeFileName.Replace(invalidChar, '_');
        }

        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            safeFileName = "export";
        }

        return Path.Combine(Path.GetTempPath(), "exports", safeFileName);
    }

    private static void EnsureDirectoryExists(string fullPath)
    {
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }
}
