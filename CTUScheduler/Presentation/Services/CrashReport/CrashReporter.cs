using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using Serilog;

namespace CTUScheduler.Presentation.Services.CrashReport;

public static class CrashReporter
{
    public static ICrashReportService? Current { get; set; }
    public static ICrashReportPresenter? EmergencyPresenter { get; set; }

    public static void Show(Exception? exception, bool isFatal = false)
    {
        if (exception is null) return;

        try
        {
            if (Current != null)
            {
                Current.ShowCrashReport(exception, isFatal);
            }
            else
            {
                ShowEmergency(exception, isFatal);
            }
        }
        catch (Exception ex)
        {
            Log.ForContext("ShortTypeName", "Host")
                .Fatal(ex, "Failed to handle crash via CrashReporter");
        }
    }

    private static void ShowEmergency(Exception exception, bool isFatal)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            _ = OpenEmergencyWindowAsync(exception, isFatal, null);
        }
        else
        {
            var waitHandle = new ManualResetEventSlim(false);
            Dispatcher.UIThread.Post(() => _ = OpenEmergencyWindowAsync(exception, isFatal, waitHandle));

            if (isFatal)
            {
                waitHandle.Wait();
            }
        }
    }

    private static async Task OpenEmergencyWindowAsync(Exception exception, bool isFatal, ManualResetEventSlim? waitHandle)
    {
        try
        {
            if (EmergencyPresenter is not null)
            {
                var vm = new CrashReportViewModel(exception, isFatal);
                await EmergencyPresenter.ShowCrashAsync(vm, isFatal);
            }
            else
            {
                Log.ForContext("ShortTypeName", "Host")
                    .Fatal(exception, "Crash occurred before EmergencyPresenter was initialized.");
            }
        }
        catch (Exception ex)
        {
            Log.ForContext("ShortTypeName", "Host")
                .Fatal(ex, "Failed to display emergency crash report.");
        }
        finally
        {
            waitHandle?.Set();
            if (isFatal)
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    desktop.Shutdown(1);
                }
                else if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS() && !OperatingSystem.IsBrowser())
                {
                    Environment.Exit(1);
                }
            }
        }
    }
}
