using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Xaml.Interactivity;
using CTUScheduler.Presentation.Services.UserInteractionService.Implementations.Ursa.Notifications.Base;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using CTUScheduler.Presentation.Shared.Behaviors;
using CTUScheduler.Presentation.Shared.Models;
using Microsoft.Extensions.Logging;
using Notification = Ursa.Controls.Notification;
using WindowNotificationManager = Ursa.Controls.WindowNotificationManager;

namespace CTUScheduler.Presentation.Services.UserInteractionService.Implementations.Ursa.Notifications;

public class UrsaNotification(
    IViewContextService viewContextService,
    ILogger<UrsaNotification> logger)
    : UrsaInteractionManagerBase<WindowNotificationManager>(viewContextService, logger), INotificationService
{
    protected override WindowNotificationManager CreateManager(TopLevel context)
    {
        var manager = new WindowNotificationManager(context) { MaxItems = 5, Position = NotificationPosition.BottomRight };
        Interaction.GetBehaviors(manager).Add(new SafeAreaPaddingBehavior { UseMargin = true });
        return manager;
    }

    protected override void UninstallManager(WindowNotificationManager manager) => manager.Uninstall();

    protected override object CreateFinalContent(object content, string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return content;

        // Nếu có title -> noti có tiêu đề
        return content is string msg
            ? new Notification(title, msg) // content là string
            : new ManagedNotification(title, content); // content là ViewModel phức tạp
    }

    protected override void InvokeShow(WindowNotificationManager manager, NotificationType type, object content,
        in NotificationOptions opt)
    {
        var onCloseAction = opt.OnClose;
        manager.Show(content,
            type,
            expiration: opt.Expiration,
            showIcon: opt.ShowIcon,
            showClose: opt.ShowClose,
            onClick: opt.OnClick,
            onClose: reason => onCloseAction?.Invoke(MapReason(reason)),
            classes: opt.Classes
        );
    }
}