using System;
using System.IO;

namespace CTUScheduler.AppServices.Abstractions;

public sealed record FileExportDescriptor
{
    public const string JsonMimeType = "application/json";
    public const string ExcelMimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string PngMimeType = "image/png";

    public string SuggestedFileName { get; }
    public string MimeType { get; }
    public string Extension { get; }
    public string FileTypeDisplayName { get; }
    public string DialogTitle { get; }

    public FileExportDescriptor(
        string suggestedFileName,
        string mimeType,
        string extension,
        string fileTypeDisplayName,
        string dialogTitle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mimeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileTypeDisplayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(dialogTitle);

        Extension = extension.StartsWith('.')
            ? extension.Trim().ToLowerInvariant()
            : $".{extension.Trim().ToLowerInvariant()}";

        SuggestedFileName = NormalizeFileName(suggestedFileName, Extension);
        MimeType = mimeType.Trim();
        FileTypeDisplayName = fileTypeDisplayName.Trim();
        DialogTitle = dialogTitle.Trim();
    }

    public static FileExportDescriptor Json(string suggestedFileName, string dialogTitle = "Lưu tệp sao lưu JSON") =>
        new(suggestedFileName, JsonMimeType, ".json", "JSON Files", dialogTitle);

    public static FileExportDescriptor Excel(string suggestedFileName, string dialogTitle = "Lưu tệp Excel") =>
        new(suggestedFileName, ExcelMimeType, ".xlsx", "Excel Workbook", dialogTitle);

    public static FileExportDescriptor Png(string suggestedFileName, string dialogTitle = "Lưu hình ảnh thời khóa biểu") =>
        new(suggestedFileName, PngMimeType, ".png", "PNG Image", dialogTitle);

    private static string NormalizeFileName(string? rawName, string extension)
    {
        string safeName = Path.GetFileName((rawName ?? string.Empty).Trim());
        foreach (char invalidChar in Path.GetInvalidFileNameChars())
        {
            safeName = safeName.Replace(invalidChar, '_');
        }

        if (string.IsNullOrWhiteSpace(safeName) || safeName == ".")
        {
            safeName = "CTU_Scheduler_Export";
        }

        if (!safeName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
        {
            safeName += extension;
        }

        return safeName;
    }
}
