using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Threading;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using Serilog;
using Ursa.Controls;

namespace CTUScheduler.Android.Services;

public sealed class AndroidCrashReportPresenter : ICrashReportPresenter
{
    private readonly IViewLocator? _viewLocator;
    private readonly ILogger<AndroidCrashReportPresenter>? _logger;

    public AndroidCrashReportPresenter()
    {
    }

    [ActivatorUtilitiesConstructor]
    public AndroidCrashReportPresenter(
        IViewLocator viewLocator,
        ILogger<AndroidCrashReportPresenter> logger)
    {
        ArgumentNullException.ThrowIfNull(viewLocator);
        ArgumentNullException.ThrowIfNull(logger);

        _viewLocator = viewLocator;
        _logger = logger;
    }

    public async Task ShowCrashAsync(CrashReportViewModel viewModel, bool isFatal)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        if (!Dispatcher.UIThread.CheckAccess())
        {
            await Dispatcher.UIThread.InvokeAsync(() => ShowCrashCoreAsync(viewModel, isFatal));
            return;
        }

        await ShowCrashCoreAsync(viewModel, isFatal);
    }

    private async Task ShowCrashCoreAsync(CrashReportViewModel viewModel, bool isFatal)
    {
        if (Application.Current?.ApplicationLifetime is not ISingleViewApplicationLifetime { MainView: { } mainView }
            || TopLevel.GetTopLevel(mainView) is null)
        {
            LogCrashUnavailable(viewModel, isFatal, "Root single-view host is not active.");
            return;
        }

        try
        {
            var control = _viewLocator?.ResolveView(viewModel) as Control
                          ?? CreateFallbackControl(viewModel);

            var options = new OverlayDialogOptions
            {
                Title = viewModel.WindowTitle,
                Buttons = DialogButton.None,
                IsCloseButtonVisible = true,
                CanLightDismiss = !isFatal
            };

            await OverlayDialog.ShowCustomAsync<object?>(
                control,
                viewModel,
                hostId: DialogIds.Root,
                options: options);
        }
        catch (Exception ex)
        {
            if (_logger is not null)
            {
                _logger.LogError(ex, "Failed to present crash report dialog (IsFatal={IsFatal}). Details: {Details}",
                    isFatal, viewModel.ErrorDetailsText);
            }
            else
            {
                Log.ForContext<AndroidCrashReportPresenter>()
                    .Error(ex, "Failed to present crash report dialog (IsFatal={IsFatal}). Details: {Details}",
                        isFatal, viewModel.ErrorDetailsText);
            }
        }
    }

    private static Control CreateFallbackControl(CrashReportViewModel viewModel)
    {
        var summary = $"{viewModel.HeaderTitle}\n{viewModel.HeaderSubtitle}\n\n{viewModel.ErrorDetailsText}";

        return new ScrollViewer
        {
            MaxHeight = 420,
            Content = new TextBlock
            {
                Text = summary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(12)
            }
        };
    }

    private void LogCrashUnavailable(CrashReportViewModel viewModel, bool isFatal, string reason)
    {
        if (_logger is not null)
        {
            _logger.LogError("Cannot display crash UI ({Reason}). IsFatal={IsFatal}. Details:\n{Details}",
                reason, isFatal, viewModel.ErrorDetailsText);
        }
        else
        {
            Log.ForContext<AndroidCrashReportPresenter>()
                .Error("Cannot display crash UI ({Reason}). IsFatal={IsFatal}. Details:\n{Details}",
                    reason, isFatal, viewModel.ErrorDetailsText);
        }
    }
}
