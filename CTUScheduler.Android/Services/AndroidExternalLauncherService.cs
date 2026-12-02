using System;
using System.IO;
using System.Threading.Tasks;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;
using AndroidActivityFlags = global::Android.Content.ActivityFlags;
using AndroidActivityNotFoundException = global::Android.Content.ActivityNotFoundException;
using AndroidApplication = global::Android.App.Application;
using AndroidFileProvider = AndroidX.Core.Content.FileProvider;
using AndroidIntent = global::Android.Content.Intent;
using JavaFile = Java.IO.File;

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
            var authority = $"{context.PackageName}.fileprovider";
            using var javaFile = new JavaFile(filePath);
            var uri = AndroidFileProvider.GetUriForFile(context, authority, javaFile);
            var mimeType = GetMimeType(filePath);

            using var intent = new AndroidIntent(AndroidIntent.ActionView);
            intent.SetDataAndType(uri, mimeType);
            intent.AddFlags(AndroidActivityFlags.GrantReadUriPermission | AndroidActivityFlags.NewTask);

            context.StartActivity(intent);
            return Task.FromResult(true);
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

    private static string GetMimeType(string filePath)
    {
        return Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".png" => "image/png",
            _ => "*/*"
        };
    }
}
