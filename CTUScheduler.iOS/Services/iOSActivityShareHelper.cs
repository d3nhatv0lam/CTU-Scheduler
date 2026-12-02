using System;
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
