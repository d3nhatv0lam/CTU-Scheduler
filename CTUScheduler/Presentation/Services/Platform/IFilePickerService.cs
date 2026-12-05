using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared.Results;

namespace CTUScheduler.Presentation.Services.Platform;

public sealed record FileOpenFilter(
    string DisplayName,
    IReadOnlyList<string> Patterns,
    IReadOnlyList<string> MimeTypes,
    IReadOnlyList<string> AppleUtis)
{
    public static FileOpenFilter Json { get; } = new(
        "JSON Files",
        ["*.json"],
        ["application/json", "text/plain", "application/octet-stream"],
        ["public.json", "public.text"]);
}

public sealed class PickedFile(string fileName, Stream content, IDisposable? owner = null) : IAsyncDisposable
{
    public string FileName { get; } = fileName;
    public Stream Content { get; } = content;

    public async ValueTask DisposeAsync()
    {
        await Content.DisposeAsync();
        owner?.Dispose();
    }
}

public interface IFilePickerService
{
    Task<OperationResult<PickedFile>> PickFileAsync(
        string title,
        FileOpenFilter filter,
        CancellationToken ct = default);
}
