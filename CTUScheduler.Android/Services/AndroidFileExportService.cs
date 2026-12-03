using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Core.Models.Shared.Results;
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
    private readonly IAndroidDocumentSaveLauncher _documentSaveLauncher;
    private readonly ILogger<AndroidFileExportService> _logger;

    public AndroidFileExportService(
        IAndroidDocumentSaveLauncher documentSaveLauncher,
        ILogger<AndroidFileExportService> logger)
    {
        ArgumentNullException.ThrowIfNull(documentSaveLauncher);
        ArgumentNullException.ThrowIfNull(logger);

        _documentSaveLauncher = documentSaveLauncher;
        _logger = logger;
    }

    public Task<OperationResult<string>> ExportAsync(
        FileExportDescriptor descriptor,
        Func<Stream, Task> writeContentAsync,
        FileExportMode mode = FileExportMode.SaveAs,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(writeContentAsync);

        return mode == FileExportMode.Share
            ? ExportViaShareSheetAsync(descriptor, writeContentAsync, ct)
            : ExportViaDocumentPickerAsync(descriptor, writeContentAsync, ct);
    }

    private async Task<OperationResult<string>> ExportViaDocumentPickerAsync(
        FileExportDescriptor descriptor,
        Func<Stream, Task> writeContentAsync,
        CancellationToken ct)
    {
        try
        {
            var targetUri = await _documentSaveLauncher.CreateDocumentAsync(
                descriptor.SuggestedFileName,
                descriptor.MimeType,
                ct);

            if (targetUri is null)
            {
                return OperationResult<string>.Failed("Lưu tệp đã bị hủy.", kind: OperationFailureReason.UserAction);
            }

            using var buffer = new MemoryStream();
            await writeContentAsync(buffer);
            ct.ThrowIfCancellationRequested();

            var resolver = AndroidApplication.Context.ContentResolver
                ?? throw new InvalidOperationException("Không thể truy cập ContentResolver để ghi tệp.");

            buffer.Position = 0;
            await using var outputStream = resolver.OpenOutputStream(targetUri, "wt")
                ?? throw new IOException("Không thể mở luồng ghi cho tệp đã chọn.");
            await buffer.CopyToAsync(outputStream, ct);
            await outputStream.FlushAsync(ct);

            return OperationResult<string>.Success(targetUri.ToString() ?? descriptor.SuggestedFileName);
        }
        catch (OperationCanceledException)
        {
            return OperationResult<string>.Failed("Lưu tệp đã bị hủy.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save file {FileName} via Android document picker", descriptor.SuggestedFileName);
            return OperationResult<string>.FromException(ex);
        }
    }

    private async Task<OperationResult<string>> ExportViaShareSheetAsync(
        FileExportDescriptor descriptor,
        Func<Stream, Task> writeContentAsync,
        CancellationToken ct)
    {
        try
        {
            using var buffer = new MemoryStream();
            await writeContentAsync(buffer);
            ct.ThrowIfCancellationRequested();

            var filePath = BuildCacheExportPath(descriptor.SuggestedFileName);
            buffer.Position = 0;
            await using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await buffer.CopyToAsync(fileStream, ct);
            }

            ShareExportedFile(filePath, descriptor.MimeType, descriptor.DialogTitle);
            return OperationResult<string>.Success(filePath);
        }
        catch (OperationCanceledException)
        {
            return OperationResult<string>.Failed("Chia sẻ tệp đã bị hủy.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to share file {FileName}", descriptor.SuggestedFileName);
            return OperationResult<string>.FromException(ex);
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

        return Path.Combine(exportsDir, suggestedFileName);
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
    }
}
