# Phase 2: Pre-flight, Khởi tạo `CTUScheduler.Mobile.UI`, `CTUScheduler.Android`, `CTUScheduler.iOS` & CI/CD

**Mục tiêu:** Thiết lập tầng UI Mobile dùng chung (`CTUScheduler.Mobile.UI`) và hai Head project mỏng (`CTUScheduler.Android`, `CTUScheduler.iOS`) cùng toàn bộ native adapters, AOT/Trimming readiness và GitHub Actions CI.

---

## 0. Pre-flight Môi trường (Coordinator chạy trước khi mở Phase 2)

> **Trạng thái xác nhận:** Người dùng đã cài sẵn Android SDK / Android Studio trên máy Windows và đồng ý chạy bước Pre-flight kiểm tra workload ngoài sandbox (`BypassSandbox: true`).
> **Lưu ý Sandbox trên Windows:** Trong sandbox mặc định, `dotnet workload list` lỗi `Cannot open Service Control Manager on computer '.'`. Coordinator phải chạy các lệnh kiểm tra môi trường dưới đây với **`BypassSandbox: true`**:

1. Kiểm tra workload & SDK trên máy Windows:
   ```bash
   dotnet workload list
   adb devices
   ```
2. Nếu chưa có `android` workload:
   ```bash
   dotnet workload install android
   ```
3. Kiểm tra đã có ít nhất 1 Android Emulator AVD hoặc thiết bị thật kết nối (`adb devices`) để phục vụ Phase 3–5.
4. **Quyền độc tôn tệp dùng chung:** Coordinator tự tạo khung `.csproj` rỗng cho `CTUScheduler.Mobile.UI` và đăng ký các project mới vào [CTU Scheduler.slnx](../../../CTU%20Scheduler.slnx). Hai worker song song (`android-head-builder` và `ios-head-builder`) **chạy trên `Workspace: "share"`** và **không chạm** `.slnx`.
5. **Kiểm tra `<UseArtifactsOutput>true</UseArtifactsOutput>`** (`Directory.Build.props:4`): Nếu `Microsoft.Android.Sdk` / `Microsoft.iOS.Sdk` báo lỗi đường dẫn artifacts khi đóng gói, đặt `<UseArtifactsOutput>false</UseArtifactsOutput>` cục bộ trong `CTUScheduler.Android.csproj` và `CTUScheduler.iOS.csproj`.

---

## 1. Thư viện UI Dùng chung: `CTUScheduler.Mobile.UI` (`net10.0`)

- **Vai trò:** Chứa toàn bộ giao diện Mobile (UX flow cảm ứng 1 tay & Tablet) dùng chung cho `CTUScheduler.Android`, `CTUScheduler.iOS` (và tùy chọn Mobile Web trên `.Browser`).
- **Biên dịch XAML 100% trên Windows:** Vì nhắm mục tiêu `net10.0`, mọi thay đổi `.axaml` của cả Android lẫn iOS đều được kiểm tra `x:CompileBindings="True"` ngay trên Windows bằng `dotnet build CTUScheduler.Mobile.UI/CTUScheduler.Mobile.UI.csproj`.
- **Gói NuGet (Tinh gọn, tương thích AOT & WASM):**
  - `Avalonia` (`12.1.6`), `Avalonia.Controls.ItemsRepeater` (`12.0.0`), `Avalonia.Fonts.Inter` (`12.1.6`)
  - `Semi.Avalonia` (`12.1.0.2`) *(KHÔNG cài `Semi.Avalonia.DataGrid` — gói này đã được gỡ hoàn toàn khỏi `CTUScheduler.csproj` ở Phase 1B sang `CTUScheduler.Desktop.UI` nên không bị kéo bắc cầu vào Mobile)*
  - `Irihi.Ursa` (`2.3.1`), `Irihi.Ursa.ReactiveUIExtension` (`2.0.0`), `Irihi.Ursa.Themes.Semi` (`2.3.1`) *(dùng `OverlayDialogHost`, `OverlayDrawer`, `Skeleton`, `Toast`, `Notification` — KHÔNG dùng `UrsaWindow`)*
  - `Material.Icons.Avalonia` (`3.0.2`)
  - `LiveChartsCore.SkiaSharpView.Avalonia` (`2.2.0`)
  - `ReactiveUI.Avalonia` (`12.0.3`), `ReactiveUI.SourceGenerators` (`3.2.0`), `Xaml.Behaviors.Avalonia` (`12.1.5`)
- **Cấu trúc thư mục:**
  ```text
  CTUScheduler.Mobile.UI/
  ├── CTUScheduler.Mobile.UI.csproj
  ├── Controls/             (4 Adaptive Controls: AdaptiveNavigationShell, AdaptiveTopBar, AdaptiveSheet, SegmentedBar)
  ├── Styles/
  │   ├── MobileCommon.axaml
  │   ├── Theme.Android.axaml   (Material 3 overlay tokens & ControlThemes)
  │   └── Theme.iOS.axaml       (iOS HIG overlay tokens & ControlThemes)
  ├── ViewModels/           (Mobile Sub-ViewModels mỏng: MobileDayAgendaState, MobileCourseCartSheetState...)
  ├── Templates/            (MobileLayoutTemplate.cs)
  ├── Views/                (Shells/, Shared/, Features/*/)
  └── Extensions/           (MobileUiServiceExtensions.cs gọi 5 cụm đăng ký DI tường minh)
  ```

---

## 2. Thiết kế `CTUScheduler.Android` (`net10.0-android` Head)

### 2.1. Cấu trúc & `.csproj`
```text
CTUScheduler.Android/
├── CTUScheduler.Android.csproj
├── MainActivity.cs
├── AndroidManifest.xml
├── Resources/
│   ├── values/styles.xml
│   ├── xml/file_paths.xml
│   └── mipmap-*/
└── Services/
    ├── AndroidExternalLauncherService.cs
    ├── AndroidFileExportService.cs
    ├── AndroidCrashReportPresenter.cs
    └── AndroidPlatformThemeSetup.cs
```
- `TargetFramework`: `net10.0-android`, `SupportedOSPlatformVersion`: `24.0`, `TargetSdkVersion`: `35.0` *(đạt chuẩn Google Play hiện hành)*.
- `ApplicationId`: `io.github.ctuscheduler.app` *(đã chốt; nên tạo sẵn GitHub Organization `ctuscheduler` miễn phí để giữ chỗ domain `ctuscheduler.github.io`)*.
- **Chiến lược phát hành 2 giai đoạn:**
  - *Giai đoạn 1 (GitHub Releases):* Cấu hình Release ký APK (`AndroidPackageFormat=apk`) cho sinh viên tải cài trực tiếp.
  - *Giai đoạn 2 (Google Play):* Sẵn sàng xuất `.aab` (`AndroidPackageFormat=aab`), giữ Target SDK mới nhất và tách keystore ký ứng dụng an toàn qua GitHub Secrets / local properties không commit.
- Packages: `Avalonia.Android` (`12.1.6`), `ReactiveUI.Avalonia.Microsoft.Extensions.DependencyInjection` (`12.0.3`), `Serilog.Sinks.File`, `Serilog.Sinks.Debug`.
- ProjectReferences: `CTUScheduler` + `CTUScheduler.Mobile.UI`.

### 2.2. `MainActivity.cs`, Edge-to-Edge & System Back
- Kế thừa `AvaloniaMainActivity<App>`, cấu hình `WindowSoftInputMode = SoftInput.AdjustResize`.
- `CustomizeAppBuilder`: gọi `AddInfrastructureServices()`, `AddApplicationServices()`, `AddSharedPresentationServices()`, `AddMobileUiViews()`, `AddAndroidServices()`.
- Trong `AfterSetup`: nạp `MobileCommon.axaml` + `Theme.Android.axaml` + `MobileLayoutTemplate` vào `App`.
- Bật edge-to-edge (`WindowCompat.SetDecorFitsSystemWindows(Window, false)`), nối `TopLevel.BackRequested` vào `IBackNavigationCoordinator` và nối `IActivatableLifetime` vào `ConnectivityService` + `SessionHeartbeatService`.

### 2.3. Android Manifest, `FileProvider` & Adapters
- `AndroidManifest.xml`: `INTERNET`, `ACCESS_NETWORK_STATE`, khai báo `androidx.core.content.FileProvider` trỏ `Resources/xml/file_paths.xml`.
- **`AndroidExternalLauncherService`:** `OpenUrlAsync` dùng `TopLevel.Launcher.LaunchUriAsync`; `OpenFileAsync` (PDF) dùng `FileProvider.GetUriForFile` + `Intent.ActionView` (`GrantReadUriPermission`).
- **`AndroidFileExportService`:** Ghi `.xlsx` / `.png` vào `CacheDir` và mở Share Sheet (`Intent.ActionSend` + `Intent.CreateChooser`) hoặc lưu qua `TopLevel.StorageProvider.SaveFilePickerAsync`.
- **`AndroidCrashReportPresenter`:** Hiển thị `CrashReportView` (`UserControl`) qua `OverlayDialog`.

---

## 3. Thiết kế `CTUScheduler.iOS` (`net10.0-ios` Head)

### 3.1. Cấu trúc & `.csproj`
```text
CTUScheduler.iOS/
├── CTUScheduler.iOS.csproj
├── Main.cs
├── AppDelegate.cs
├── Info.plist
└── Services/
    ├── iOSExternalLauncherService.cs
    ├── iOSFileExportService.cs
    ├── iOSCrashReportPresenter.cs
    └── iOSPlatformThemeSetup.cs
```
- `TargetFramework`: `net10.0-ios`, `SupportedOSPlatformVersion`: `15.0`.
- `ApplicationId`: `io.github.ctuscheduler.app` *(đồng bộ với Android)*.
- **Sẵn sàng App Store / TestFlight:** Khai báo đầy đủ `PrivacyInfo.xcprivacy` / mô tả quyền trong `Info.plist`, bật `UIRequiresFullScreen = false` cho iPad Split View, không gọi private APIs.
- Packages: `Avalonia.iOS` (`12.1.6`), `ReactiveUI.Avalonia.Microsoft.Extensions.DependencyInjection` (`12.0.3`), `Serilog.Sinks.File`, `Serilog.Sinks.Debug`.
- ProjectReferences: `CTUScheduler` + `CTUScheduler.Mobile.UI`.

### 3.2. `AppDelegate.cs`, `Info.plist` & Adapters
- `AppDelegate : AvaloniaAppDelegate<App>`: đăng ký Shared + `AddMobileUiViews()` + `AddiOSServices()`, nạp `MobileCommon.axaml` + `Theme.iOS.axaml` + `MobileLayoutTemplate`.
- `Info.plist`: `UIRequiresFullScreen = false` (hỗ trợ iPad Split View / Slide Over), hỗ trợ Portrait & Landscape, `NSPhotoLibraryAddUsageDescription` tiếng Việt.
- **`iOSExternalLauncherService`:** `OpenUrlAsync` dùng `TopLevel.Launcher.LaunchUriAsync`; `OpenFileAsync` dùng `UIDocumentInteractionController` / `UIActivityViewController`.
- **`iOSFileExportService`:** Ghi `.xlsx` / `.png` vào thư mục tạm, mở `UIActivityViewController` (bắt buộc gắn `PopoverPresentationController.SourceView`/`SourceRect` cho iPad).
- **`iOSCrashReportPresenter`:** Hiển thị `CrashReportView` qua `OverlayDialog`.

---

## 4. Chuẩn hóa AOT & Trimming

1. **Không `Scrutor` reflection scanning** ở Shared, `Desktop.UI`, `Mobile.UI`. Toàn bộ ViewModel & View đăng ký tường minh bằng DI và dùng `x:CompileBindings="True"`.
2. **Serialization (`WorkspaceRepository.cs`, `UserPreferencesRepository.cs`):**
   - Mốc MVP: khai báo `<TrimmerRootAssembly Include="CTUScheduler" />` trong `.Android` (Release) và `.iOS`.
   - Mốc hoàn thiện: bổ sung `JsonSerializerContext` (`[JsonSerializable]`) để hỗ trợ full trimming.
3. **Thư viện thứ 3:** `ClosedXML` (đã bỏ `AdjustToContents()`), `LiveChartsCore`, `PdfPig`, `HtmlAgilityPack`, `Semi.Avalonia`, `Irihi.Ursa` — smoke-test bản `Release` trên Android AOT/Trim và iOS Simulator.

---

## 5. CI/CD GitHub Actions (`.github/workflows/mobile-ci.yaml`)

1. Job `desktop-and-shared` (`windows-latest` / `ubuntu-latest`): `dotnet build` (`Desktop`, `Desktop.UI`, `Mobile.UI`) & `dotnet test`.
2. Job `android` (`ubuntu-latest`): cài `dotnet workload install android` → `dotnet build CTUScheduler.Android/CTUScheduler.Android.csproj -c Release` (xuất `.apk` unsigned làm artifact).
3. Job `ios` (`macos-latest`): cài `dotnet workload install ios` → `dotnet build CTUScheduler.iOS/CTUScheduler.iOS.csproj -c Release -r iossimulator-arm64` (xác minh biên dịch + AOT/linker).

---

## 6. Verification Gate 2

1. Coordinator merge 2 worktree của `android-head-builder` và `ios-head-builder`.
2. `dotnet build "CTU Scheduler.slnx" -c Debug` (Desktop + Desktop.UI + Mobile.UI + Tests — 0 errors).
3. `dotnet build CTUScheduler.Android/CTUScheduler.Android.csproj -c Debug` (0 errors, cài chạy được lên Android Emulator).
4. `dotnet test tests/CTUScheduler.Tests/CTUScheduler.Tests.csproj` (100% pass).
