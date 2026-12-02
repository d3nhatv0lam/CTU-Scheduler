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

namespace CTUScheduler.iOS.Services;

public sealed class iOSCrashReportPresenter : ICrashReportPresenter
{
    private readonly IViewLocator? _viewLocator;
    private readonly ILogger<iOSCrashReportPresenter>? _logger;

    public iOSCrashReportPresenter()
    {
    }

    [ActivatorUtilitiesConstructor]
    public iOSCrashReportPresenter(
        IViewLocator? viewLocator = null,
        ILogger<iOSCrashReportPresenter>? logger = null)
    {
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
        if (Application.Current?.ApplicationLifetime is not ISingleViewApplicationLifetime { MainView: not null })
        {
            _logger?.LogWarning(
                "Crash report overlay skipped because MainView is not active (Fatal={IsFatal}): {Details}",
                isFatal,
                viewModel.ErrorDetailsText);
            Log.ForContext("ShortTypeName", "CrashReport")
                .Error("Crash report (MainView inactive, Fatal={IsFatal}): {Details}",
                    isFatal,
                    viewModel.ErrorDetailsText);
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
            _logger?.LogError(ex, "Failed to present crash report overlay. Original crash: {Details}", viewModel.ErrorDetailsText);
            Log.ForContext("ShortTypeName", "CrashReport")
                .Error(ex, "Failed to present crash report overlay. Original crash: {Details}", viewModel.ErrorDetailsText);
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
}
