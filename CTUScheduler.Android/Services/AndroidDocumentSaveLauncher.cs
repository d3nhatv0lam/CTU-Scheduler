using System;
using System.Threading;
using System.Threading.Tasks;
using AndroidIntent = global::Android.Content.Intent;
using AndroidResult = global::Android.App.Result;
using AndroidUri = global::Android.Net.Uri;

namespace CTUScheduler.Android.Services;

public sealed class AndroidDocumentSaveLauncher : IAndroidDocumentSaveLauncher
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _sync = new();
    private Action<AndroidIntent>? _launchAction;
    private TaskCompletionSource<AndroidUri?>? _pendingTcs;

    internal void AttachLauncher(Action<AndroidIntent> launchAction)
    {
        ArgumentNullException.ThrowIfNull(launchAction);
        lock (_sync)
        {
            _launchAction = launchAction;
        }
    }

    internal void DetachLauncher(Action<AndroidIntent> launchAction)
    {
        TaskCompletionSource<AndroidUri?>? pendingToCancel = null;
        lock (_sync)
        {
            if (ReferenceEquals(_launchAction, launchAction))
            {
                _launchAction = null;
                pendingToCancel = _pendingTcs;
                _pendingTcs = null;
            }
        }

        pendingToCancel?.TrySetResult(null);
    }

    internal void CompleteResult(AndroidResult resultCode, AndroidIntent? data)
    {
        TaskCompletionSource<AndroidUri?>? pending;
        lock (_sync)
        {
            pending = _pendingTcs;
            _pendingTcs = null;
        }

        if (pending is null)
            return;

        AndroidUri? uri = resultCode == AndroidResult.Ok ? data?.Data : null;
        pending.TrySetResult(uri);
    }

    public async Task<AndroidUri?> CreateDocumentAsync(
        string suggestedFileName,
        string mimeType,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suggestedFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mimeType);

        await _gate.WaitAsync(ct);
        try
        {
            Action<AndroidIntent>? launchAction;
            var tcs = new TaskCompletionSource<AndroidUri?>(TaskCreationOptions.RunContinuationsAsynchronously);

            lock (_sync)
            {
                launchAction = _launchAction;
                if (launchAction is null)
                {
                    throw new InvalidOperationException("Không tìm thấy Activity đang hoạt động để mở hộp thoại lưu tệp.");
                }

                _pendingTcs = tcs;
            }

            using var ctRegistration = ct.Register(() =>
            {
                lock (_sync)
                {
                    if (ReferenceEquals(_pendingTcs, tcs))
                    {
                        _pendingTcs = null;
                    }
                }

                tcs.TrySetCanceled(ct);
            });

            var intent = new AndroidIntent(AndroidIntent.ActionCreateDocument);
            intent.AddCategory(AndroidIntent.CategoryOpenable);
            intent.SetType(mimeType);
            intent.PutExtra(AndroidIntent.ExtraTitle, suggestedFileName);

            try
            {
                launchAction(intent);
            }
            catch
            {
                lock (_sync)
                {
                    if (ReferenceEquals(_pendingTcs, tcs))
                    {
                        _pendingTcs = null;
                    }
                }

                throw;
            }

            return await tcs.Task;
        }
        finally
        {
            _gate.Release();
        }
    }
}
