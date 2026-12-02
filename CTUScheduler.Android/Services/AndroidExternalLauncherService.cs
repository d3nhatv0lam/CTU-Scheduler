using System;
using System.IO;
using System.Threading.Tasks;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;
using AndroidActivityFlags = global::Android.Content.ActivityFlags;
using AndroidActivityNotFoundException = global::Android.Content.ActivityNotFoundException;
using AndroidApplication = global::Android.App.Application;
using AndroidClipData = global::Android.Content.ClipData;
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
            var shareablePath = EnsureShareableCachePath(context, filePath);
            var authority = $"{context.PackageName}.fileprovider";
            using var javaFile = new JavaFile(shareablePath);
            var uri = AndroidFileProvider.GetUriForFile(context, authority, javaFile);
            var mimeType = GetMimeType(shareablePath);

            if (IsLogOrTextFile(shareablePath))
            {
                ShareFileWithChooser(context, uri, mimeType, "Chia sẻ tệp nhật ký");
                return Task.FromResult(true);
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
                ShareFileWithChooser(context, uri, mimeType, "Chia sẻ tệp");
                return Task.FromResult(true);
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

    private static string EnsureShareableCachePath(global::Android.Content.Context context, string sourcePath)
    {
        var cacheRoot = context.CacheDir!.AbsolutePath;
        var exportsDir = Path.Combine(cacheRoot, "exports");
        if (!Directory.Exists(exportsDir))
        {
            Directory.CreateDirectory(exportsDir);
        }

        var normalizedSource = Path.GetFullPath(sourcePath);
        var normalizedExports = Path.GetFullPath(exportsDir);
        if (normalizedSource.StartsWith(normalizedExports + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return normalizedSource;
        }

        var fileName = Path.GetFileName(normalizedSource);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = $"shared_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt";
        }

        var destinationPath = Path.Combine(exportsDir, fileName);
        using var sourceStream = new FileStream(normalizedSource, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var destStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
        sourceStream.CopyTo(destStream);
        return destinationPath;
    }

    private static void ShareFileWithChooser(
        global::Android.Content.Context context,
        global::Android.Net.Uri? contentUri,
        string mimeType,
        string chooserTitle)
    {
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
            ".txt" or ".log" => "text/plain",
            _ => "*/*"
        };
    }
}
