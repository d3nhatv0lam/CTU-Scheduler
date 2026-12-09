using System;
using System.IO;
using System.Linq;
using CTUScheduler.Core.Models.Settings;

namespace CTUScheduler.Core.Helpers;

public static class PathProvider
{
    public static string GetAppDataRoot()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var path = Path.Combine(root, AppConstants.AppFolderName);

        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        return path;
    }

    public static string GetLogFolder()
    {
        var path = AppConstants.Paths.LogFolderPath;
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        return path;
    }

    public static string GetLogPath() => Path.Combine(GetLogFolder(), "log-.txt");

    public static string? GetLatestLogFile()
    {
        var logFolder = GetLogFolder();
        if (!Directory.Exists(logFolder)) return null;

        return Directory.EnumerateFiles(logFolder, "*.txt")
            .Select(path => new FileInfo(path))
            .OrderByDescending(info => info.LastWriteTimeUtc)
            .FirstOrDefault()
            ?.FullName;
    }
}