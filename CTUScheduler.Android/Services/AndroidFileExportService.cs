using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Services.Platform;
using Microsoft.Extensions.Logging;
using AndroidActivityFlags = global::Android.Content.ActivityFlags;
using AndroidApplication = global::Android.App.Application;
using AndroidClipData = global::Android.Content.ClipData;
using AndroidFileProvider = AndroidX.Core.Content.FileProvider;
using AndroidIntent = global::Android.Content.Intent;
using JavaFile = Java.IO.File;

namespace CTUScheduler.Android.Services;

public sealed class AndroidFileExportService : IFileExportService
{
    private const string ExcelMimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string ImageMimeType = "image/png";
    private const string JsonMimeType = "application/json";
    private readonly ILogger<AndroidFileExportService> _logger;

    public AndroidFileExportService(ILogger<AndroidFileExportService> logger)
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

            var filePath = BuildCacheExportPath(suggestedFileName);
            buffer.Position = 0;
            await using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await buffer.CopyToAsync(fileStream, ct);
            }

            ShareExportedFile(filePath, ExcelMimeType, "Chia sẻ tệp Excel");
            return OperationResult<string>.Success(filePath);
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
            var filePath = BuildCacheExportPath(suggestedFileName);
            await File.WriteAllBytesAsync(filePath, pngBytes, ct);

            ShareExportedFile(filePath, ImageMimeType, "Chia sẻ hình ảnh");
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

            var filePath = BuildCacheExportPath(suggestedFileName);
            buffer.Position = 0;
            await using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await buffer.CopyToAsync(fileStream, ct);
            }

            ShareExportedFile(filePath, JsonMimeType, "Chia sẻ tệp sao lưu JSON");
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

    private static string BuildCacheExportPath(string suggestedFileName)
    {
        var cacheRoot = AndroidApplication.Context.CacheDir!.AbsolutePath;
        var exportsDir = Path.Combine(cacheRoot, "exports");
        if (!Directory.Exists(exportsDir))
        {
            Directory.CreateDirectory(exportsDir);
        }

        var safeFileName = Path.GetFileName(suggestedFileName.Trim());
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            safeFileName = safeFileName.Replace(invalidChar, '_');
        }

        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            safeFileName = "export";
        }

        return Path.Combine(exportsDir, safeFileName);
    }

    private static void ShareExportedFile(string filePath, string mimeType, string chooserTitle)
    {
        var context = AndroidApplication.Context;
        var authority = $"{context.PackageName}.fileprovider";
        using var javaFile = new JavaFile(filePath);
        var contentUri = AndroidFileProvider.GetUriForFile(context, authority, javaFile);

        using var sendIntent = new AndroidIntent(AndroidIntent.ActionSend);
        sendIntent.SetType(mimeType);
        sendIntent.PutExtra(AndroidIntent.ExtraStream, contentUri);
        sendIntent.ClipData = AndroidClipData.NewRawUri((string?)null, contentUri);
        sendIntent.AddFlags(AndroidActivityFlags.GrantReadUriPermission);

        using var chooserIntent = AndroidIntent.CreateChooser(sendIntent, chooserTitle);
        if (chooserIntent is not null)
        {
            chooserIntent.AddFlags(AndroidActivityFlags.NewTask);
            context.StartActivity(chooserIntent);
        }
        else
        {
            sendIntent.AddFlags(AndroidActivityFlags.NewTask);
            context.StartActivity(sendIntent);
        }
    }
}
