using System;
using System.IO;
using System.Threading.Tasks;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;
using AndroidActivityFlags = global::Android.Content.ActivityFlags;
using AndroidActivityNotFoundException = global::Android.Content.ActivityNotFoundException;
using AndroidApplication = global::Android.App.Application;
using AndroidIntent = global::Android.Content.Intent;

namespace CTUScheduler.Android.Services;

public sealed class AndroidExternalLauncherService : AvaloniaExternalLauncherService
{
    private readonly ILogger<AndroidExternalLauncherService> _logger;

    public AndroidExternalLauncherService(
        IViewContextService viewContextService,
        ILogger<AndroidExternalLauncherService> logger)
        : base(viewContextService, logger)
    {
        _logger = logger;
    }

    public override Task<bool> OpenFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return Task.FromResult(false);

        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Cannot open missing local file on Android: {FilePath}", filePath);
            return Task.FromResult(false);
        }

        try
        {
            var context = AndroidApplication.Context;
            var shareablePath = AndroidFileShareHelper.EnsureShareableCachePath(context, filePath);
            var uri = AndroidFileShareHelper.GetContentUri(context, shareablePath);
            var mimeType = GetMimeType(shareablePath);

            if (IsLogOrTextFile(shareablePath))
            {
                var chooserTitle = Path.GetExtension(shareablePath).Equals(".log", StringComparison.OrdinalIgnoreCase)
                    ? "Chia sẻ tệp nhật ký"
                    : "Chia sẻ tệp";
                return Task.FromResult(AndroidFileShareHelper.ShareFileWithChooser(context, uri, mimeType, chooserTitle));
            }

            try
            {
                using var intent = new AndroidIntent(AndroidIntent.ActionView);
                intent.SetDataAndType(uri, mimeType);
                intent.AddFlags(AndroidActivityFlags.GrantReadUriPermission | AndroidActivityFlags.NewTask);
                context.StartActivity(intent);
                return Task.FromResult(true);
            }
            catch (AndroidActivityNotFoundException)
            {
                return Task.FromResult(AndroidFileShareHelper.ShareFileWithChooser(context, uri, mimeType, "Chia sẻ tệp"));
            }
        }
        catch (AndroidActivityNotFoundException ex)
        {
            _logger.LogWarning(ex, "No Android activity found to open file: {FilePath}", filePath);
            return Task.FromResult(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to open local file on Android: {FilePath}", filePath);
            return Task.FromResult(false);
        }
    }

    private static bool IsLogOrTextFile(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return ext.Equals(".txt", StringComparison.OrdinalIgnoreCase)
               || ext.Equals(".log", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetMimeType(string filePath)
    {
        return Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".png" => "image/png",
            ".json" => "application/json",
            ".txt" or ".log" => "text/plain",
            _ => "*/*"
        };
    }
}
