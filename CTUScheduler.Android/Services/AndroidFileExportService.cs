using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;
using AndroidApplication = global::Android.App.Application;

namespace CTUScheduler.Android.Services;

public sealed class AndroidFileExportService : IFileExportService
{
    private readonly IViewContextService _viewContextService;
    private readonly ILogger<AndroidFileExportService> _logger;

    public AndroidFileExportService(
        IViewContextService viewContextService,
        ILogger<AndroidFileExportService> logger)
    {
        ArgumentNullException.ThrowIfNull(viewContextService);
        ArgumentNullException.ThrowIfNull(logger);

        _viewContextService = viewContextService;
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
            : ExportViaStorageProviderAsync(descriptor, writeContentAsync, ct);
    }

    private async Task<OperationResult<string>> ExportViaStorageProviderAsync(
        FileExportDescriptor descriptor,
        Func<Stream, Task> writeContentAsync,
        CancellationToken ct)
    {
        try
        {
            // shortcut: buffer into MemoryStream before opening picker so write failures never leave a 0-byte file;
            // stream directly if export payloads ever grow beyond a few megabytes.
            using var buffer = new MemoryStream();
            await writeContentAsync(buffer);
            ct.ThrowIfCancellationRequested();

            var file = await PickSaveFileAsync(descriptor);
            if (file is null)
            {
                return OperationResult<string>.Failed("Lưu tệp đã bị hủy.", kind: OperationFailureReason.UserAction);
            }

            ct.ThrowIfCancellationRequested();

            buffer.Position = 0;
            await using (var outputStream = await file.OpenWriteAsync())
            {
                if (outputStream.CanSeek)
                {
                    outputStream.SetLength(0);
                }

                await buffer.CopyToAsync(outputStream, ct);
                await outputStream.FlushAsync(ct);
            }

            return OperationResult<string>.Success(file.TryGetLocalPath() ?? file.Name);
        }
        catch (OperationCanceledException)
        {
            return OperationResult<string>.Failed("Lưu tệp đã bị hủy.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save file {FileName} via Android StorageProvider", descriptor.SuggestedFileName);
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

            var context = AndroidApplication.Context;
            var filePath = AndroidFileShareHelper.BuildCacheExportPath(context, descriptor.SuggestedFileName);
            buffer.Position = 0;
            await using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await buffer.CopyToAsync(fileStream, ct);
            }

            var contentUri = AndroidFileShareHelper.GetContentUri(context, filePath);
            if (!AndroidFileShareHelper.ShareFileWithChooser(context, contentUri, descriptor.MimeType, descriptor.DialogTitle))
            {
                return OperationResult<string>.Failed("Không thể mở hộp thoại chia sẻ tệp trên thiết bị.");
            }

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

    private Task<IStorageFile?> PickSaveFileAsync(FileExportDescriptor descriptor)
    {
        return Dispatcher.UIThread.InvokeAsync(async () =>
        {
            var storageProvider = ResolveStorageProvider();
            if (storageProvider is null || !storageProvider.CanSave)
            {
                throw new InvalidOperationException("Không tìm thấy giao diện đang hoạt động để mở hộp thoại lưu tệp.");
            }

            return await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = descriptor.DialogTitle,
                SuggestedFileName = descriptor.SuggestedFileName,
                DefaultExtension = descriptor.Extension.TrimStart('.'),
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    new FilePickerFileType(descriptor.FileTypeDisplayName)
                    {
                        Patterns = [$"*{descriptor.Extension}"],
                        MimeTypes = [descriptor.MimeType]
                    }
                ]
            });
        });
    }

    private IStorageProvider? ResolveStorageProvider()
    {
        if (_viewContextService.CurrentTopLevel?.StorageProvider is { } provider)
        {
            return provider;
        }

        if (Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime { MainView: { } mainView })
        {
            return TopLevel.GetTopLevel(mainView)?.StorageProvider;
        }

        return null;
    }
}
