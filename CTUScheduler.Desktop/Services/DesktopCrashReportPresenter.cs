using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CTUScheduler.Desktop.Views;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Services.CrashReport;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;

namespace CTUScheduler.Desktop.Services;

public sealed class DesktopCrashReportPresenter : ICrashReportPresenter
{
    private readonly IViewContextService? _viewContextService;

    public DesktopCrashReportPresenter()
    {
    }

    public DesktopCrashReportPresenter(IViewContextService viewContextService)
    {
        _viewContextService = viewContextService;
    }

    public async Task ShowCrashAsync(CrashReportViewModel viewModel, bool isFatal)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var window = new CrashReportWindow { DataContext = viewModel };
        window.Closed += (_, _) => tcs.TrySetResult();

        Window? owner = _viewContextService?.CurrentTopLevel as Window;
        if (owner is null && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            owner = desktop.Windows.FirstOrDefault(w => w.IsVisible && w is not CrashReportWindow)
                   ?? desktop.MainWindow;
        }

        if (owner is { IsVisible: true })
        {
            await window.ShowDialog(owner);
        }
        else
        {
            window.Show();
            window.Activate();
        }

        await tcs.Task;
    }
}
