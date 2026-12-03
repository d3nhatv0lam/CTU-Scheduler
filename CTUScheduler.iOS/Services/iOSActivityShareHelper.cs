using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreGraphics;
using Foundation;
using Microsoft.Extensions.Logging;
using UIKit;

namespace CTUScheduler.iOS.Services;

internal static class iOSActivityShareHelper
{
    private static readonly object ActiveDelegatesSync = new();
    private static readonly HashSet<object> ActiveDelegates = [];

    public static Task<bool> ShareFileAsync(string filePath, ILogger logger, CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<bool>(ct);

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        UIApplication.SharedApplication.InvokeOnMainThread(() =>
        {
            try
            {
                if (ct.IsCancellationRequested)
                {
                    tcs.TrySetCanceled(ct);
                    return;
                }

                var presenter = GetTopMostViewController();
                if (presenter is null)
                {
                    logger.LogWarning("Cannot present UIActivityViewController without an active UIViewController: {FilePath}", filePath);
                    tcs.TrySetResult(false);
                    return;
                }

                var fileUrl = NSUrl.FromFilename(filePath);
                var activityController = new UIActivityViewController([fileUrl], null);

                // iPad requires an anchor source view/rect on PopoverPresentationController to avoid a runtime crash.
                if (activityController.PopoverPresentationController is { } popover && presenter.View is { } sourceView)
                {
                    popover.SourceView = sourceView;
                    popover.SourceRect = new CGRect(sourceView.Bounds.GetMidX(), sourceView.Bounds.GetMidY(), 1, 1);
                    popover.PermittedArrowDirections = 0;
                }

                presenter.PresentViewController(activityController, true, null);
                tcs.TrySetResult(true);
            }
            catch (OperationCanceledException)
            {
                tcs.TrySetCanceled(ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to present UIActivityViewController for path: {FilePath}", filePath);
                tcs.TrySetResult(false);
            }
        });

        return tcs.Task;
    }

    public static Task<(bool Presented, string? SavedPath)> ExportDocumentAsync(
        string filePath,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<(bool, string?)>(ct);

        var tcs = new TaskCompletionSource<(bool, string?)>(TaskCreationOptions.RunContinuationsAsynchronously);

        UIApplication.SharedApplication.InvokeOnMainThread(() =>
        {
            UIDocumentPickerViewController? picker = null;
            DocumentExportDelegate? pickerDelegate = null;
            AdaptiveDismissDelegate? dismissDelegate = null;
            CancellationTokenRegistration ctRegistration = default;

            void ReleaseResources()
            {
                ctRegistration.Dispose();
                if (pickerDelegate is not null) UntrackDelegate(pickerDelegate);
                if (dismissDelegate is not null) UntrackDelegate(dismissDelegate);
            }

            try
            {
                if (ct.IsCancellationRequested)
                {
                    tcs.TrySetCanceled(ct);
                    return;
                }

                var presenter = GetTopMostViewController();
                if (presenter is null)
                {
                    logger.LogWarning("Cannot present UIDocumentPickerViewController without an active UIViewController: {FilePath}", filePath);
                    tcs.TrySetResult((false, null));
                    return;
                }

                var fileUrl = NSUrl.FromFilename(filePath);
                picker = new UIDocumentPickerViewController([fileUrl], asCopy: true);

                pickerDelegate = new DocumentExportDelegate(filePath, tcs, ReleaseResources);
                TrackDelegate(pickerDelegate);
                picker.Delegate = pickerDelegate;

                if (picker.PresentationController is { } presentationController)
                {
                    dismissDelegate = new AdaptiveDismissDelegate(tcs, ReleaseResources);
                    TrackDelegate(dismissDelegate);
                    presentationController.Delegate = dismissDelegate;
                }

                ctRegistration = ct.Register(() =>
                {
                    if (tcs.TrySetCanceled(ct))
                    {
                        ReleaseResources();
                        UIApplication.SharedApplication.InvokeOnMainThread(() =>
                        {
                            if (picker.PresentingViewController is not null)
                            {
                                picker.DismissViewController(true, null);
                            }
                        });
                    }
                });

                presenter.PresentViewController(picker, true, null);
            }
            catch (OperationCanceledException)
            {
                ReleaseResources();
                tcs.TrySetCanceled(ct);
            }
            catch (Exception ex)
            {
                ReleaseResources();
                logger.LogWarning(ex, "Failed to present UIDocumentPickerViewController for path: {FilePath}", filePath);
                tcs.TrySetResult((false, null));
            }
        });

        return tcs.Task;
    }

    private static void TrackDelegate(object instance)
    {
        lock (ActiveDelegatesSync)
        {
            ActiveDelegates.Add(instance);
        }
    }

    private static void UntrackDelegate(object instance)
    {
        lock (ActiveDelegatesSync)
        {
            ActiveDelegates.Remove(instance);
        }
    }

    private sealed class DocumentExportDelegate : UIDocumentPickerDelegate
    {
        private readonly string _fallbackPath;
        private readonly TaskCompletionSource<(bool Presented, string? SavedPath)> _tcs;
        private readonly Action _onCompleted;

        public DocumentExportDelegate(
            string fallbackPath,
            TaskCompletionSource<(bool Presented, string? SavedPath)> tcs,
            Action onCompleted)
        {
            _fallbackPath = fallbackPath;
            _tcs = tcs;
            _onCompleted = onCompleted;
        }

        public override void DidPickDocument(UIDocumentPickerViewController controller, NSUrl[] urls)
        {
            string savedPath = urls.FirstOrDefault()?.Path ?? _fallbackPath;
            _onCompleted();
            _tcs.TrySetResult((true, savedPath));
        }

        public override void WasCancelled(UIDocumentPickerViewController controller)
        {
            _onCompleted();
            _tcs.TrySetResult((true, null));
        }
    }

    private sealed class AdaptiveDismissDelegate : UIAdaptivePresentationControllerDelegate
    {
        private readonly TaskCompletionSource<(bool Presented, string? SavedPath)> _tcs;
        private readonly Action _onCompleted;

        public AdaptiveDismissDelegate(
            TaskCompletionSource<(bool Presented, string? SavedPath)> tcs,
            Action onCompleted)
        {
            _tcs = tcs;
            _onCompleted = onCompleted;
        }

        public override void DidDismiss(UIPresentationController presentationController)
        {
            _onCompleted();
            _tcs.TrySetResult((true, null));
        }
    }

    private static UIViewController? GetTopMostViewController()
    {
        var activeWindows = UIApplication.SharedApplication.ConnectedScenes
            .OfType<UIWindowScene>()
            .Where(scene => scene.ActivationState == UISceneActivationState.ForegroundActive)
            .SelectMany(scene => scene.Windows)
            .ToArray();

        var window = activeWindows.FirstOrDefault(w => w.IsKeyWindow)
            ?? activeWindows.FirstOrDefault()
            ?? UIApplication.SharedApplication.ConnectedScenes
                .OfType<UIWindowScene>()
                .SelectMany(scene => scene.Windows)
                .FirstOrDefault(w => w.IsKeyWindow);

        var controller = window?.RootViewController;
        while (controller is not null)
        {
            if (controller.PresentedViewController is { } presented)
            {
                controller = presented;
                continue;
            }

            if (controller is UINavigationController { VisibleViewController: { } visible })
            {
                controller = visible;
                continue;
            }

            if (controller is UITabBarController { SelectedViewController: { } selected })
            {
                controller = selected;
                continue;
            }

            break;
        }

        return controller;
    }
}
