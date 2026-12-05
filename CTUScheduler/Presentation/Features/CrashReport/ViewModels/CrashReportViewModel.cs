using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using CTUScheduler.AppServices.Helpers;
using CTUScheduler.Core.Helpers;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Services.ApplicationLifetime;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using CTUScheduler.Presentation.Shared.Interfaces;
using Irihi.Avalonia.Shared.Contracts;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Features.CrashReport.ViewModels;

public partial class CrashReportViewModel : ViewModelBase, IRequestClose, IDialogContext
{
    private readonly IAppLifecycleService? _appLifecycleService;
    private readonly IExternalLauncherService? _externalLauncherService;
    private readonly IViewContextService? _viewContextService;

    private event EventHandler<object?>? _dialogRequestClose;
    public event Action<object?>? RequestClose;

    event EventHandler<object?>? IDialogContext.RequestClose
    {
        add => _dialogRequestClose += value;
        remove => _dialogRequestClose -= value;
    }

    void IDialogContext.Close() => Close();

    public bool IsFatal { get; }
    public bool CanRestartApp => _appLifecycleService?.CanRestart
                                 ?? (!OperatingSystem.IsBrowser() &&
                                     !OperatingSystem.IsAndroid() &&
                                     !OperatingSystem.IsIOS() &&
                                     (OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()));
    public string WindowTitle { get; }
    public string HeaderTitle { get; }
    public string HeaderSubtitle { get; }
    public string ErrorDetailsText { get; }

    [Reactive] private bool _muteThisError;
    [Reactive] private string _copyButtonText = "Sao chép lỗi";

    public ReactiveCommand<Unit, Unit> CopyErrorCommand { get; }
    public ReactiveCommand<Unit, Unit> OpenLogFolderCommand { get; }
    public ReactiveCommand<Unit, Unit> RestartAppCommand { get; }
    public ReactiveCommand<Unit, Unit> CloseCommand { get; }

    public CrashReportViewModel(
        Exception? exception,
        bool isFatal,
        IAppLifecycleService? appLifecycleService,
        IExternalLauncherService? externalLauncherService = null,
        IViewContextService? viewContextService = null)
    {
        _appLifecycleService = appLifecycleService;
        _externalLauncherService = externalLauncherService;
        _viewContextService = viewContextService;
        IsFatal = isFatal;

        WindowTitle = isFatal
            ? "CTU Scheduler - Sự cố ứng dụng nghiêm trọng"
            : "CTU Scheduler - Đã xảy ra lỗi tác vụ";

        HeaderTitle = isFatal
            ? "SỰ CỐ ỨNG DỤNG NGHIÊM TRỌNG"
            : "ĐÃ XẢY RA LỖI TÁC VỤ";

        HeaderSubtitle = isFatal
            ? "Ứng dụng gặp sự cố ngoài dự kiến và không thể tiếp tục hoạt động."
            : "Có lỗi phát sinh trong quá trình xử lý tác vụ này. Bạn có thể tiếp tục sử dụng ứng dụng.";

        ErrorDetailsText = BuildErrorDetails(exception);

        CopyErrorCommand = ReactiveCommand.CreateFromTask(CopyErrorAsync);
        OpenLogFolderCommand = ReactiveCommand.CreateFromTask(OpenLogFolderAsync);
        RestartAppCommand = ReactiveCommand.Create(RestartApp);
        CloseCommand = ReactiveCommand.Create(() => Close());
    }

    public CrashReportViewModel(Exception? exception = null, bool isFatal = false)
        : this(exception, isFatal, null, null, null)
    {
    }

    private static string BuildErrorDetails(Exception? ex)
    {
        var asm = Assembly.GetEntryAssembly() ?? typeof(CrashReportViewModel).Assembly;
        var infoVer = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                      ?? asm.GetName().Version?.ToString(3) ?? "1.1.0";

        var time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var os = Environment.OSVersion.ToString();

        if (ex is null)
        {
            return $"Thời gian: {time}\nPhiên bản: {infoVer}\nHệ điều hành: {os}\nKhông có thông tin ngoại lệ.";
        }

        return $"Thời gian: {time}\n" +
               $"Phiên bản: {infoVer}\n" +
               $"Hệ điều hành: {os}\n" +
               $"Ngoại lệ: {ex.GetType().FullName}\n" +
               $"Thông điệp: {ex.Message}\n\n" +
               $"Vết ngăn xếp (StackTrace):\n{ex.StackTrace}";
    }

    private async Task CopyErrorAsync()
    {
        try
        {
            var clipboard = ResolveClipboard();
            if (clipboard is not null)
            {
                await clipboard.SetTextAsync(ErrorDetailsText);
                await clipboard.FlushAsync();
                CopyButtonText = "Đã chép!";
                await Task.Delay(2000);
                CopyButtonText = "Sao chép lỗi";
            }
        }
        catch
        {
            // Bỏ qua lỗi clipboard
        }
    }

    private IClipboard? ResolveClipboard()
    {
        if (_viewContextService?.CurrentTopLevel?.Clipboard is { } contextClipboard)
        {
            return contextClipboard;
        }

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var topLevel = desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
            return topLevel?.Clipboard;
        }

        if (Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime { MainView: { } mainView })
        {
            return TopLevel.GetTopLevel(mainView)?.Clipboard;
        }

        return null;
    }

    private async Task OpenLogFolderAsync()
    {
        try
        {
            string? targetPath = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS()
                ? PathProvider.GetLatestLogFile()
                : PathProvider.GetLogFolder();

            if (string.IsNullOrWhiteSpace(targetPath)) return;
            if (!File.Exists(targetPath) && !Directory.Exists(targetPath)) return;

            if (_externalLauncherService is not null)
            {
                await _externalLauncherService.OpenFileAsync(targetPath);
            }
            else if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                ProcessHelper.OpenUrl(targetPath);
            }
        }
        catch
        {
            // Bỏ qua nếu không thể mở trình quản lý tệp
        }
    }

    private void RestartApp()
    {
        if (_appLifecycleService != null)
        {
            _appLifecycleService.Restart();
        }
        else if (CanRestartApp)
        {
            FallbackRestart();
        }
    }

    private void FallbackRestart()
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true,
                    WorkingDirectory = AppContext.BaseDirectory
                });
            }
        }
        catch
        {
            // ignored
        }
        finally
        {
            ShutdownApp();
        }
    }

    public void Close(object? result = null)
    {
        RequestClose?.Invoke(result);
        _dialogRequestClose?.Invoke(this, result);
        if (IsFatal)
        {
            ShutdownApp();
        }
    }

    private void ShutdownApp()
    {
        if (_appLifecycleService != null)
        {
            _appLifecycleService.Shutdown();
        }
        else if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown(1);
        }
        else if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS() && !OperatingSystem.IsBrowser())
        {
            Environment.Exit(1);
        }
    }
}
