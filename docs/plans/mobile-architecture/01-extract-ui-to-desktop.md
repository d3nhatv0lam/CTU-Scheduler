# Phase 1: Kế hoạch Tách Contracts (1A) & Tách UI sang `CTUScheduler.Desktop.UI` + `CTUScheduler.Desktop` (1B)

**Mục tiêu:** Biến `CTUScheduler` thành thư viện lõi thuần túy (0 View `.axaml`, 0 `Window`, 0 `Velopack`), chuyển toàn bộ UserControl Desktop sang `CTUScheduler.Desktop.UI` (tái sử dụng cho cả Desktop và `.Browser` Web sau này) và giữ phần vỏ `Window`/OS tại `CTUScheduler.Desktop`.

---

## Phần 1A — Subagent `infra-contracts-decoupler` (Chạy tuần tự trước)

*Phạm vi file được phép sửa:* `CTUScheduler/Core/**`, `CTUScheduler/AppServices/**`, `CTUScheduler/Infrastructure/**` *(trừ xóa Velopack ở 1B)*, `CTUScheduler/Presentation/Services/**`, `CTUScheduler/Presentation/Features/*/ViewModels/**`, `CTUScheduler/Presentation/Shells/*/ViewModels/**`, `CTUScheduler/Presentation/Extensions/**`, `CTUScheduler/App.axaml.cs`.

### 1. Tạo các Abstraction & Sửa ranh giới tầng tại `CTUScheduler`
1. **`IExternalLauncherService`** (`CTUScheduler/Presentation/Services/Platform/IExternalLauncherService.cs`):
   - *Đặt đúng tầng `Presentation/Services/Platform/` (chỉ được gọi bởi ViewModels; tránh rò rỉ `Avalonia.Controls.TopLevel` hay `IViewContextService` xuống `AppServices`/`Infrastructure`).*
   - `Task<bool> OpenUrlAsync(string url);` *(bản mặc định tại `Presentation/Services/Platform/` dùng `TopLevel.Launcher.LaunchUriAsync` qua `IViewContextService.CurrentTopLevel`)*
   - `Task<bool> OpenFileAsync(string filePath);` *(implement riêng theo Head: Desktop `ProcessHelper.OpenUrl`, Android `FileProvider` + `Intent.ActionView`, iOS `UIActivityViewController`)*
   - Cập nhật 3 call sites đã xác minh:
     - `MainViewModel.cs:77` (`OpenGithubRepoCommand`)
     - `ContactViewModel.cs:50` (`OpenUrlCommand`)
     - `LoginViewModel.cs:149` (`OpenTeachingPlanCommand`)
2. **`IFileExportService` + Cập nhật `IExcelExporterService`**:
   - Trong `IExcelExporterService` & `ExcelExporterService.cs:12-77` *(thuộc `Infrastructure/Excel/`)*:
     - Thêm overload ghi ra `Stream` (`ExportTimetableToStreamAsync(ScheduleBlueprint, Stream)`, `ExportTimetablesToStreamAsync(..., Stream)`).
     - Gỡ bỏ 2 lệnh gọi `explorer.exe` tại `ExcelExporterService.cs:30-33` và `66-69`.
   - Trong `TimetableExcelBuilder.cs:232`:
     - Xóa `sheet.Columns().AdjustToContents();` (tránh `FontNotFoundException` trên Android/iOS/WASM).
     - Đặt độ rộng cố định cho 4 cột thông tin giảng viên (`listStartCol` → `listStartCol + 3`), ví dụ `28, 10, 24, 12`.
   - Tạo `IFileExportService` (`CTUScheduler/Presentation/Services/Platform/IFileExportService.cs`) *(UI Platform Port cho StorageProvider / Share Sheet)*:
     - `Task<OperationResult<string>> ExportExcelAsync(string suggestedFileName, Func<Stream, Task> writeWorkbookAsync, CancellationToken ct = default);`
     - `Task<OperationResult> ExportImageAsync(string suggestedFileName, byte[] pngBytes, CancellationToken ct = default);`
   - Cập nhật `TimetableManagerViewModel.cs:206-226` và `TimetableLayoutBaseViewModel.cs:145-170` thay thế `Environment.SpecialFolder.DesktopDirectory` bằng `IFileExportService`. *(Giữ nguyên `LoadScheduleCommand`/`SaveScheduleCommand` tại `TimetableManagerViewModel.cs:63-64` vì đã dùng `IStorageFile` chuẩn đa nền tảng).*
3. **`IAppBootstrapService`:**
   - Rút `_userSettingService.InitializeAsync(ct)` ra khỏi `SplashScreenViewModel.cs:166` vào `IAppBootstrapService.InitializeAsync(CancellationToken ct)` để Desktop (`SplashScreenWindow`) và Mobile (`SingleView`) dùng chung 1 pipeline khởi tạo.
4. **`AssemblyVersionUpdateService` (`CTUScheduler/Infrastructure/Services/Update/AssemblyVersionUpdateService.cs`):**
   - Implement `CTUScheduler.AppServices.Abstractions.IUpdateService` ở đúng tầng `Infrastructure`: đọc phiên bản từ `Assembly.GetEntryAssembly()`, `IsInstalled = false`, `CheckForUpdatesAsync` trả `UpdateCheckResult.NoUpdate(...)`.
   - Đăng ký làm mặc định trong `CTUScheduler` (và được `VelopackUpdateService` override tại Composition Root của `CTUScheduler.Desktop`).
5. **`ICrashReportPresenter` + Dọn `CrashReportViewModel`:**
   - `ICrashReportPresenter.ShowCrashAsync(CrashReportViewModel vm, bool isFatal)` đặt tại `Presentation/Services/CrashReport/`.
   - Cập nhật `CrashReportService.cs:80` và `CrashReporter.cs:71` gọi qua `ICrashReportPresenter` (bỏ `new CrashReportWindow` khỏi Shared).
   - Trong `CrashReportViewModel.cs:119-174`:
     - `OpenLogFolder` gọi qua `IExternalLauncherService.OpenFileAsync(PathProvider.GetLogFolder())` (hoặc ẩn khi Head không hỗ trợ mở thư mục).
     - Bổ sung property `bool CanRestartApp` (`OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()` và không phải Browser) để ẩn nút Restart trên Android/iOS.
6. **Xử lý `new View` & `Window` còn lại (Tuân thủ No Service Locator):**
   - **Quy tắc `architecture.md:21-22`:** Cấm tuyệt đối inject `IServiceProvider` vào các factory/service mới (`IRootViewFactory`, `ITimetableViewFactory`, `ICrashReportPresenter`). Luôn dùng typed constructor injection hoặc delegate `Func<...>` cụ thể do Composition Root đăng ký.
   - `ITimetableViewFactory`: `Control CreateTimetableView(TimetableViewModel vm)` (hoặc resolve qua `IViewLocator`) để `TimetablePreviewRenderer.cs:56` không gọi `new TimetableView()`.
   - `IRootViewFactory` (hoặc `ISingleViewFactory`): `Control CreateRootView()` để `AppStartup.cs:62` không gọi `new SingleView()`.
   - `UrsaDialogService.cs:82-99` (`ShowWindowDialog`): tự fallback sang `ShowModal` (`OverlayDialog`) khi `_viewContextService.CurrentTopLevel is not Window`.
7. **Mạng, LiveCharts Font & Shared DI (`SharedPresentationServiceExtensions.cs`):**
   - `ConnectivityService.cs:20-21`: đổi `PRIMARY_URI` & `BACKUP_URI` sang `https://` (`https://connectivitycheck.gstatic.com/generate_204`), thêm `Pause()` / `Resume()`.
   - `App.axaml.cs:29-31`: tải `SKTypeface` từ font nhúng `avares://CTUScheduler/Assets/Fonts/ReadexPro-Regular.ttf` qua `AssetLoader.Open(...)` thay fallback `"Segoe UI"`; chuyển `this.AttachDeveloperTools()` ra khỏi `CTUScheduler/App.axaml.cs:23`.
   - Tách `DesktopServiceExtensions.cs` thành `SharedPresentationServiceExtensions.AddSharedPresentationServices(...)` đăng ký tường minh ViewModels & Presentation Services (bỏ `Scrutor` reflection scanning để sẵn sàng AOT).

---

## Phần 1B — Subagent `desktop-ui-extractor` (Chạy sau khi Phase 1A xong)

*Phạm vi file được phép sửa:* `CTUScheduler/CTUScheduler.csproj`, `CTUScheduler/App.axaml`, xóa các View đã chuyển khỏi `CTUScheduler/Presentation/`, tạo `CTUScheduler.Desktop.UI/`, cập nhật `CTUScheduler.Desktop/`, cập nhật `CTU Scheduler.slnx`.

### 1. Tạo `CTUScheduler.Desktop.UI` (`net10.0` Class Library)
- Packages: `Avalonia` (`12.1.6`), `Avalonia.Controls.ItemsRepeater` (`12.0.0`), `Semi.Avalonia` (`12.1.0.2`), `Semi.Avalonia.DataGrid` (`12.1.0.2`), `Irihi.Ursa` (`2.3.1`), `Irihi.Ursa.ReactiveUIExtension` (`2.0.0`), `Irihi.Ursa.Themes.Semi` (`2.3.1`), `LiveChartsCore.SkiaSharpView.Avalonia` (`2.2.0`), `Material.Icons.Avalonia` (`3.0.2`), `ReactiveUI.Avalonia` (`12.0.3`), `Xaml.Behaviors.Avalonia` (`12.1.5`).
- ProjectReference: `..\CTUScheduler\CTUScheduler.csproj`.
- **Chuyển từ `CTUScheduler` sang `CTUScheduler.Desktop.UI` (toàn bộ `UserControl`, KHÔNG có `Window`):**
  - Shells: `MainView`, `MainShellView`.
  - Features: `LoginView`, `HomeView`, `TimetableManagerView`, `TimetableLayoutView`, `TimetableView`, `DesktopLayoutTemplate` (từ `LayoutTemplate.cs`), `SchedulingDialogView`, `SchedulingWizardView`, `SelectionView`, `FindCourseView`, `AvoidanceFilterView`, `TimetableSchedulerView`, `GradesView`, `GradeTranscriptListView`, `GradeChartsView`, `ContactView`, `SettingView`.
  - Shared Views & Desktop Styles: `ConfirmDialogView`, `PaginationView`, `CrashReportView` (tách phần nội dung từ `CrashReportWindow` để dùng chung được cho cả `.Browser` Web nếu cần), `Controls.axaml`, `Controls.Button.axaml`, `Controls.Textbox.axaml`, `Scheduling/Shared/Styles/controls.axaml`, `TimetableManager/Styles/Controls.axaml`.
- Cập nhật các `<StyleInclude Source="avares://CTUScheduler/Presentation/Shared/Styles/Controls.axaml" />` (và các style Desktop vừa chuyển) sang `avares://CTUScheduler.Desktop.UI/...` *(giữ nguyên `avares://CTUScheduler/Assets/...`, `Colors.axaml`, `Fonts.axaml`, `BoxShadow.axaml`, `Ripple/Theme.axaml`, `Locale.vi-VN.axaml`)*.
- Tạo `DesktopUiServiceExtensions.AddDesktopUiViews(this IServiceCollection)` đăng ký tường minh `IViewFor<TViewModel>` + `ITimetableViewFactory` + `DesktopLayoutTemplate`.

### 2. Tinh gọn `CTUScheduler.Desktop` (`net10.0`, `WinExe`)
- ProjectReference: `..\CTUScheduler\CTUScheduler.csproj` và `..\CTUScheduler.Desktop.UI\CTUScheduler.Desktop.UI.csproj`.
- Giữ phần đặc thù Desktop OS:
  - `Program.cs` (gắn `this.AttachDeveloperTools()` trong `AfterSetup` nếu `DEBUG`, nạp Desktop Styles & `DesktopLayoutTemplate` vào `App`).
  - `MainWindow.axaml(.cs)`, `SplashScreenWindow.axaml(.cs)`, `CrashReportWindow.axaml(.cs)`, `UpdateView.axaml(.cs)`.
  - `VelopackUpdateService.cs` (chuyển từ `CTUScheduler/Infrastructure/Services/Update/` sang đây, và xóa `Velopack` khỏi `CTUScheduler.csproj:52`).
  - `DesktopExternalLauncherService`, `DesktopFileExportService`, `DesktopCrashReportPresenter`, `DesktopAppStartup`.
- Dọn sạch khỏi `CTUScheduler.csproj`: gỡ `Semi.Avalonia.DataGrid` (`L50`), `Velopack` (`L52`), `AvaloniaUI.DiagnosticsSupport` (`L29`), toàn bộ `<Compile Update>` (`L56-125`) và `<AdditionalFiles>` (`L127-140`) — chuyển `Semi.Avalonia.DataGrid` sang `CTUScheduler.Desktop.UI` để không bị kéo bắc cầu sang `Mobile.UI`, `.Android`, `.iOS`.
- Dọn sạch khỏi `CTUScheduler/App.axaml`: gỡ `<semi:DataGridSemiTheme/>` (`L25`) và các Desktop `<StyleInclude>` (`Controls.axaml`, `Controls.Textbox.axaml`, `Controls.Button.axaml` tại `L27-30`, cùng `<timetableTemplates:LayoutTemplate />` tại `L34`); các style/template riêng được từng Head nạp trong `AfterSetup`.
- Xóa `SingleView.axaml(.cs)` cũ khỏi `CTUScheduler` (được tạo mới chuẩn Mobile trong `CTUScheduler.Mobile.UI` ở Phase 3).

---

## Verification Gate 1

1. `dotnet build "CTU Scheduler.slnx" -c Debug` (0 errors).
2. `dotnet build "CTU Scheduler.slnx" -c Release` (0 errors).
3. `dotnet test tests/CTUScheduler.Tests/CTUScheduler.Tests.csproj` (100% pass).
4. Chạy `CTUScheduler.Desktop`: kiểm tra SplashScreen → Login → Home → TimetableManager → SchedulingWizard → Export Excel / Copy Image → Grades → Contact → ConfirmExit.
