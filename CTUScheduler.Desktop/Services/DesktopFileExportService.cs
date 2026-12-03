using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Core.Models.Shared.Results;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Desktop.Services;

public sealed class DesktopFileExportService : IFileExportService
{
    private readonly ILogger<DesktopFileExportService> _logger;

    public DesktopFileExportService(ILogger<DesktopFileExportService> logger)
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
            var file = await PickSaveFileAsync(descriptor);
            if (file is null)
            {
                return OperationResult<string>.Failed("Xuất file đã bị hủy.", kind: OperationFailureReason.UserAction);
            }

            using var buffer = new MemoryStream();
            await writeContentAsync(buffer);
            ct.ThrowIfCancellationRequested();

            buffer.Position = 0;
            await using (var destination = await file.OpenWriteAsync())
            {
                if (destination.CanSeek)
                {
                    destination.SetLength(0);
                }

                await buffer.CopyToAsync(destination, ct);
            }

            string savedTarget = file.TryGetLocalPath() ?? file.Name;
            return OperationResult<string>.Success(savedTarget);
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

    private static async Task<IStorageFile?> PickSaveFileAsync(FileExportDescriptor descriptor)
    {
        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            var storageProvider = ResolveStorageProvider();
            if (storageProvider is null || !storageProvider.CanSave)
            {
                throw new InvalidOperationException("Không tìm thấy cửa sổ chính để mở hộp thoại lưu tệp.");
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

    private static IStorageProvider? ResolveStorageProvider()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow?.StorageProvider;
        }

        return null;
    }
}
