using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Presentation.Services.Platform;

public sealed class AvaloniaFilePickerService(
    IViewContextService viewContextService,
    ILogger<AvaloniaFilePickerService> logger) : IFilePickerService
{
    public async Task<OperationResult<PickedFile>> PickFileAsync(
        string title,
        FileOpenFilter filter,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        try
        {
            var file = await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                var provider = ResolveStorageProvider();
                if (provider is null || !provider.CanOpen)
                {
                    throw new InvalidOperationException("Không thể mở hộp thoại chọn tệp trên thiết bị này.");
                }

                var avaloniaFilter = new FilePickerFileType(filter.DisplayName)
                {
                    Patterns = filter.Patterns,
                    MimeTypes = filter.MimeTypes,
                    AppleUniformTypeIdentifiers = filter.AppleUtis
                };

                // Avalonia's AndroidStorageProvider filters out FilePickerFileTypes.All and attaches
                // Intent.ExtraMimeTypes whenever any other filter has MimeTypes, graying out .json files in Downloads.
                IReadOnlyList<FilePickerFileType> filters = OperatingSystem.IsAndroid()
                    ? [FilePickerFileTypes.All]
                    : [avaloniaFilter];

                var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = title,
                    AllowMultiple = false,
                    FileTypeFilter = filters
                });

                return files.FirstOrDefault();
            });

            if (file is null)
            {
                return OperationResult<PickedFile>.Failed("Đã hủy chọn tệp.", kind: OperationFailureReason.UserAction);
            }

            ct.ThrowIfCancellationRequested();

            try
            {
                var stream = await file.OpenReadAsync();
                return OperationResult<PickedFile>.Success(new PickedFile(file.Name, stream, owner: file));
            }
            catch
            {
                file.Dispose();
                throw;
            }
        }
        catch (OperationCanceledException)
        {
            return OperationResult<PickedFile>.Failed("Đã hủy chọn tệp.", kind: OperationFailureReason.UserAction);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to open file picker for {Title}", title);
            return OperationResult<PickedFile>.FromException(ex, "Không thể mở tệp đã chọn.");
        }
    }

    private IStorageProvider? ResolveStorageProvider()
    {
        if (viewContextService.CurrentTopLevel?.StorageProvider is { } provider)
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
