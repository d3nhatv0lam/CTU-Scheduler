using System.Threading.Tasks;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Models.Identifiers;

namespace CTUScheduler.Presentation.Services.UserInteractionService.Extensions;

public static class DialogServiceExtensions
{
    /// <summary>Hỏi lại trước khi làm mất dữ liệu. Bấm ra ngoài được tính là không đồng ý.</summary>
    public static async Task<bool> ConfirmAsync(
        this IDialogService dialogService, string title, string message, string confirmText, string cancelText)
    {
        using var viewModel = new ConfirmDialogViewModel
        {
            Title = title,
            Message = message,
            ConfirmText = confirmText,
            CancelText = cancelText,
            IsDestructive = true
        };

        return await dialogService.ShowModal<ConfirmDialogViewModel, bool>(viewModel, new DialogOptions
        {
            SizeMode = DialogSizeMode.Content,
            CanLightDismiss = true,
            IsCloseButtonVisible = false,
            HostId = DialogIds.Root
        });
    }
}
