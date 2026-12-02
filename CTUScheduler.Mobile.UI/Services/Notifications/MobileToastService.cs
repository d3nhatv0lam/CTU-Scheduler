using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Xaml.Interactivity;
using CTUScheduler.Presentation.Services.UserInteractionService.Implementations.Ursa.Notifications.Base;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using CTUScheduler.Presentation.Shared.Behaviors;
using Microsoft.Extensions.Logging;
using Ursa.Controls;

namespace CTUScheduler.Mobile.UI.Services.Notifications;

public sealed class MobileToastService(
    IViewContextService viewContextService,
    ILogger<MobileToastService> logger)
    : UrsaInteractionManagerBase<WindowToastManager>(viewContextService, logger), IToastService, INotificationService
{
    protected override WindowToastManager CreateManager(TopLevel context)
    {
        var manager = new WindowToastManager(context)
        {
            MaxItems = 2
        };

        Interaction.GetBehaviors(manager).Add(new SafeAreaPaddingBehavior
        {
            UseMargin = true,
            ApplyTop = true,
            ApplyBottom = false
        });

        return manager;
    }

    protected override void UninstallManager(WindowToastManager manager) => manager.Uninstall();

    protected override object CreateFinalContent(object content, string? title)
    {
        string text = content switch
        {
            string body when string.IsNullOrWhiteSpace(title) => body.Trim(),
            string body when body.Trim().StartsWith(title!.Trim(), StringComparison.OrdinalIgnoreCase) => body.Trim(),
            string body => $"{title!.Trim()}: {body.Trim()}",
            null => title?.Trim() ?? string.Empty,
            _ => string.IsNullOrWhiteSpace(title)
                ? content.ToString() ?? string.Empty
                : $"{title.Trim()}: {content}"
        };

        return new TextBlock
        {
            Text = text,
            FontSize = 13,
            FontWeight = FontWeight.Medium,
            TextWrapping = TextWrapping.Wrap,
            MaxLines = 3,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            MaxWidth = 310
        };
    }

    protected override void InvokeShow(
        WindowToastManager manager,
        NotificationType type,
        object content,
        in NotificationOptions opt)
    {
        TimeSpan maxDuration = type is NotificationType.Error or NotificationType.Warning
            ? TimeSpan.FromSeconds(4.2)
            : TimeSpan.FromSeconds(3.0);

        TimeSpan expiration = opt.Expiration is { } requested && requested > TimeSpan.Zero && requested <= maxDuration
            ? requested
            : maxDuration;

        var onClose = opt.OnClose;
        manager.Show(
            content,
            type,
            expiration: expiration,
            showIcon: opt.ShowIcon,
            showClose: false,
            onClick: opt.OnClick,
            onClose: reason => onClose?.Invoke(MapReason(reason)),
            classes: opt.Classes);
    }
}
