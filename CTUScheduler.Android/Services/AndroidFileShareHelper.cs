using System;
using System.IO;
using AndroidActivityFlags = global::Android.Content.ActivityFlags;
using AndroidActivityNotFoundException = global::Android.Content.ActivityNotFoundException;
using AndroidClipData = global::Android.Content.ClipData;
using AndroidContext = global::Android.Content.Context;
using AndroidFileProvider = AndroidX.Core.Content.FileProvider;
using AndroidIntent = global::Android.Content.Intent;
using AndroidUri = global::Android.Net.Uri;
using JavaFile = Java.IO.File;

namespace CTUScheduler.Android.Services;

internal static class AndroidFileShareHelper
{
    private static readonly TimeSpan StaleExportAge = TimeSpan.FromHours(24);

    public static string GetExportsCacheDirectory(AndroidContext context)
    {
        var cacheRoot = context.CacheDir?.AbsolutePath
            ?? throw new InvalidOperationException("Không thể truy cập thư mục cache của ứng dụng.");
        var exportsDir = Path.Combine(cacheRoot, "exports");
        Directory.CreateDirectory(exportsDir);
        CleanupStaleExports(exportsDir);
        return exportsDir;
    }

    public static string BuildCacheExportPath(AndroidContext context, string suggestedFileName)
    {
        var exportsDir = GetExportsCacheDirectory(context);
        var safeFileName = SanitizeFileName(suggestedFileName);
        return Path.Combine(exportsDir, safeFileName);
    }

    public static string EnsureShareableCachePath(AndroidContext context, string sourcePath)
    {
        var exportsDir = GetExportsCacheDirectory(context);
        var normalizedSource = Path.GetFullPath(sourcePath);
        var normalizedExports = Path.GetFullPath(exportsDir);
        if (normalizedSource.StartsWith(normalizedExports + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return normalizedSource;
        }

        var safeFileName = SanitizeFileName(Path.GetFileName(normalizedSource), fallbackExtension: ".txt");
        var destinationPath = Path.Combine(exportsDir, safeFileName);
        using var sourceStream = new FileStream(normalizedSource, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var destStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
        sourceStream.CopyTo(destStream);
        return destinationPath;
    }

    public static AndroidUri? GetContentUri(AndroidContext context, string filePath)
    {
        var authority = $"{context.PackageName}.fileprovider";
        using var javaFile = new JavaFile(filePath);
        return AndroidFileProvider.GetUriForFile(context, authority, javaFile);
    }

    public static bool ShareFileWithChooser(
        AndroidContext context,
        AndroidUri? contentUri,
        string mimeType,
        string chooserTitle)
    {
        if (contentUri is null)
            return false;

        try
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
                return true;
            }

            sendIntent.AddFlags(AndroidActivityFlags.NewTask);
            context.StartActivity(sendIntent);
            return true;
        }
        catch (AndroidActivityNotFoundException)
        {
            return false;
        }
    }

    private static string SanitizeFileName(string? rawName, string fallbackExtension = "")
    {
        var name = Path.GetFileName(rawName?.Trim() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(name) || name is "." or "..")
        {
            return $"export_{DateTime.UtcNow:yyyyMMdd_HHmmss}{fallbackExtension}";
        }

        return name;
    }

    private static void CleanupStaleExports(string exportsDir)
    {
        try
        {
            var cutoffUtc = DateTime.UtcNow - StaleExportAge;
            foreach (var file in Directory.EnumerateFiles(exportsDir))
            {
                try
                {
                    if (File.GetLastWriteTimeUtc(file) < cutoffUtc)
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                    // Ignore locked or already-removed cache files.
                }
            }
        }
        catch
        {
            // Cache cleanup is best-effort.
        }
    }
}
