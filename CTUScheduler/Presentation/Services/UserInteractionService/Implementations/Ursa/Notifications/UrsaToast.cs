using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Xaml.Interactivity;
using CTUScheduler.Presentation.Services.UserInteractionService.Implementations.Ursa.Notifications.Base;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using CTUScheduler.Presentation.Shared.Behaviors;
using Microsoft.Extensions.Logging;
using Ursa.Controls;


namespace CTUScheduler.Presentation.Services.UserInteractionService.Implementations.Ursa.Notifications;

public class UrsaToast(IViewContextService viewContextService, ILogger<UrsaToast> logger)
    : UrsaInteractionManagerBase<WindowToastManager>(viewContextService, logger), IToastService
{
    protected override WindowToastManager CreateManager(TopLevel context)
    {
        var manager = new WindowToastManager(context) { MaxItems = 5 };
        Interaction.GetBehaviors(manager).Add(new SafeAreaPaddingBehavior { UseMargin = true });
        return manager;
    }

    protected override void UninstallManager(WindowToastManager manager) => manager.Uninstall();

    protected override void InvokeShow(WindowToastManager manager, NotificationType type, object content,
        in NotificationOptions opt)
    {
        var closeAction = opt.OnClose;
        manager.Show(content,
            type,
            expiration: opt.Expiration,
            showIcon: opt.ShowIcon,
            showClose: opt.ShowClose,
            onClick: opt.OnClick,
            onClose: reason => closeAction?.Invoke(MapReason(reason)),
            classes: opt.Classes
        );
    }

}