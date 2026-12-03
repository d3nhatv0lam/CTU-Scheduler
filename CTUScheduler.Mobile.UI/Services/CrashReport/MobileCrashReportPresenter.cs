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

namespace CTUScheduler.Mobile.UI.Services.CrashReport;

public sealed class MobileCrashReportPresenter : ICrashReportPresenter
{
    private readonly IViewLocator? _viewLocator;
    private readonly ILogger<MobileCrashReportPresenter>? _logger;

    public MobileCrashReportPresenter()
    {
    }

    [ActivatorUtilitiesConstructor]
    public MobileCrashReportPresenter(
        IViewLocator viewLocator,
        ILogger<MobileCrashReportPresenter> logger)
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
            LogError(null, "Cannot display crash UI (Root single-view host is not active). IsFatal={IsFatal}. Details:\n{Details}",
                isFatal, viewModel.ErrorDetailsText);
            return;
        }

        var resolvedControl = _viewLocator?.ResolveView(viewModel) as Control;
        var isFallback = resolvedControl is null;
        var control = resolvedControl ?? CreateFallbackControl(viewModel);

        var options = new OverlayDialogOptions
        {
            Title = viewModel.WindowTitle,
            IsCloseButtonVisible = true,
            CanLightDismiss = !isFatal,
            Buttons = isFallback ? DialogButton.OK : DialogButton.None
        };

        try
        {
            await OverlayDialog.ShowCustomAsync<object?>(
                control,
                viewModel,
                hostId: DialogIds.Root,
                options: options);
        }
        catch (Exception ex)
        {
            LogError(ex, "Failed to present crash report overlay (IsFatal={IsFatal}). Details:\n{Details}",
                isFatal, viewModel.ErrorDetailsText);
        }
    }

    private static Control CreateFallbackControl(CrashReportViewModel viewModel)
    {
        return new ScrollViewer
        {
            MaxHeight = 420,
            Content = new StackPanel
            {
                Spacing = 8,
                Margin = new Thickness(12),
                Children =
                {
                    new TextBlock
                    {
                        Text = viewModel.HeaderTitle,
                        FontWeight = FontWeight.Bold,
                        TextWrapping = TextWrapping.Wrap
                    },
                    new TextBlock
                    {
                        Text = viewModel.HeaderSubtitle,
                        TextWrapping = TextWrapping.Wrap
                    },
                    new TextBlock
                    {
                        Text = viewModel.ErrorDetailsText,
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            }
        };
    }

    private void LogError(Exception? ex, string template, bool isFatal, string details)
    {
        if (_logger is not null)
        {
            _logger.LogError(ex, template, isFatal, details);
            return;
        }

        Log.ForContext<MobileCrashReportPresenter>().Error(ex, template, isFatal, details);
    }
}
