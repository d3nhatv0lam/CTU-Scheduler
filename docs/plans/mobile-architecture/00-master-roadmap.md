# Lộ trình Mở rộng Android & iOS (Sẵn sàng Web) cho CTU-Scheduler

**Trạng thái:** Kế hoạch đã cập nhật và vá toàn bộ điểm nghẽn điều phối subagent (chưa chỉnh sửa code)  
**Ngữ cảnh sản phẩm:** Xem [PRODUCT.md](../../../PRODUCT.md) (`Platform: adaptive`, `Mode: Operate`)  
**Ràng buộc kiến trúc:** Tuân thủ bất biến tầng trong [.agents/rules/architecture.md](../../../.agents/rules/architecture.md) (`Head → UI Library → Presentation (ViewModel & Services) → AppServices → Core ← Infrastructure`).

---

## 1. Mục tiêu & Phạm vi Kiến trúc

1. **Tách UI ra khỏi thư viện lõi `CTUScheduler`:** `CTUScheduler` chỉ còn Core, AppServices, Infrastructure (không Velopack), ViewModels, Presentation Services và Assets/Tokens dùng chung.
2. **Tách 2 thư viện giao diện (`net10.0`) theo đúng ngữ cảnh UX:**
   - **`CTUScheduler.Desktop.UI`** (`net10.0` Class Library): UX màn hình rộng, chuột/bàn phím (`DataGrid`, Split-pane, Hover tooltips, Shortcut) — dùng chung cho **`CTUScheduler.Desktop`** và **`CTUScheduler.Browser` (Web WASM)** sau này.
   - **`CTUScheduler.Mobile.UI`** (`net10.0` Class Library): UX cảm ứng 1 tay & Tablet (Bottom Sheet, Day-Agenda TKB, Card list ảo hóa `ItemsRepeater`, Pull-to-refresh `RefreshContainer`) — dùng chung cho **`CTUScheduler.Android`** và **`CTUScheduler.iOS`** (và sẵn sàng cho Mobile Web), nạp lớp giao diện gốc qua `Theme.Android.axaml` (Material 3) và `Theme.iOS.axaml` (iOS HIG).
3. **3 Head khởi chạy mỏng (+ đường mở cho `.Browser`):**
   - `CTUScheduler.Desktop` (`net10.0`, `WinExe`): `Program.cs`, `MainWindow`, `SplashScreenWindow`, `CrashReportWindow`, `UpdateView`, `Velopack`, Desktop adapters.
   - `CTUScheduler.Android` (`net10.0-android`): `MainActivity`, `AndroidManifest.xml`, `FileProvider`, `Theme.Android.axaml`, Android adapters.
   - `CTUScheduler.iOS` (`net10.0-ios`): `AppDelegate`, `Info.plist`, `Theme.iOS.axaml`, iOS adapters.
4. **Biên dịch XAML Mobile 100% trên Windows:** Vì toàn bộ Mobile Views nằm trong `CTUScheduler.Mobile.UI` (`net10.0`), mọi worker ở Phase 3–4 đều chạy `dotnet build CTUScheduler.Mobile.UI/CTUScheduler.Mobile.UI.csproj` để kiểm tra `x:CompileBindings="True"` ngay trên Windows, không còn code "mù" XAML iOS.

---

## 2. Sơ đồ Solution Đích (6 Project + Tests + Benchmarks)

```text
CTU Scheduler.slnx
├── CTUScheduler/                  (net10.0)         — Core + AppServices + Infrastructure (cross-platform)
│                                                      + ViewModels + Presentation Services + Assets/Tokens
├── CTUScheduler.Desktop.UI/       (net10.0)         — Desktop & Web UI Library (21 UserControl Views + Desktop Styles)
├── CTUScheduler.Mobile.UI/        (net10.0)         — Mobile Adaptive UI Library (4 Adaptive Controls + Mobile Views + M3/HIG Themes)
├── CTUScheduler.Desktop/          (net10.0, WinExe) — Desktop Head (MainWindow, SplashScreenWindow, CrashReportWindow, UpdateView, Velopack)
├── CTUScheduler.Android/          (net10.0-android) — Android Head (MainActivity, Manifest, FileProvider, Android Adapters)
├── CTUScheduler.iOS/              (net10.0-ios)     — iOS Head (AppDelegate, Info.plist, iOS Adapters)
├── [Tương lai] CTUScheduler.Browser/ (net10.0-browser) — Web WASM Head (dùng Desktop.UI / Mobile.UI)
├── tests/CTUScheduler.Tests/      (net10.0)         — Tham chiếu CTUScheduler
└── benchmarks/CTUScheduler.Benchmarks/ (net10.0)    — Tham chiếu CTUScheduler
```

> **Quy ước giữ an toàn URI tài nguyên:** `Assets/` (Fonts, Images, Logo, `Locale.vi-VN.axaml`) và các token chung (`Colors.axaml`, `Fonts.axaml`, `BoxShadow.axaml`, `Ripple/Theme.axaml`) giữ nguyên trong `CTUScheduler` với URI `avares://CTUScheduler/...` để không gãy tài nguyên trên bất kỳ thư viện/head nào.

---

## 3. Bộ Tài liệu Kế hoạch Chi tiết

| Tài liệu | Nội dung chính | Đối tượng sử dụng |
|---|---|---|
| [01-extract-ui-to-desktop.md](./01-extract-ui-to-desktop.md) | Phase 1A (rút contract/OS abstractions khỏi `CTUScheduler`) + Phase 1B (tạo `CTUScheduler.Desktop.UI` & tinh gọn `CTUScheduler.Desktop`) | `infra-contracts-decoupler`, `desktop-ui-extractor` |
| [02-setup-android-ios-heads.md](./02-setup-android-ios-heads.md) | Pre-flight Windows, tạo `CTUScheduler.Mobile.UI`, `.Android`, `.iOS`, Native Adapters, AOT/Trimming & GitHub Actions CI | Coordinator, `android-head-builder`, `ios-head-builder`, `impeccable-polisher-ci` |
| [03-design-system-impeccable-mobile.md](./03-design-system-impeccable-mobile.md) | Stack control (Avalonia 12 + Semi + Ursa Overlay), 4 Adaptive Controls, UX Flow Mobile riêng, M3 vs iOS HIG, vá tương phản `Colors.axaml` | `design-spec-architect`, `mobile-shell-primitives-builder`, toàn bộ subagent UI |
| [04-views-implementation-android-ios.md](./04-views-implementation-android-ios.md) | Bảng chữ ký ViewModel đã xác minh, đặc tả toàn bộ Views trong `CTUScheduler.Mobile.UI`, tách hàm DI theo cụm & quy trình Audit | Toàn bộ subagent Phase 3–5 |

---

## 4. Lộ trình 6 Phase & Quy tắc Điều phối Chống Xung đột

### Quy tắc điều phối bắt buộc cho Coordinator & Workers
1. **Contract-First ở Phase 1:** Phase 1A chạy tuần tự xong mới chạy Phase 1B; tuyệt đối không chạy song song khi đang tách `.csproj` và interface nền.
2. **Độc quyền tệp dùng chung:** Chỉ **Coordinator** (agent chính) sửa `CTU Scheduler.slnx`, `Directory.Build.props`, và tệp tổng hợp DI `MobileUiServiceExtensions.cs`.
3. **Worktree cô lập cho tác vụ song song:** Mọi nhóm subagent chạy song song (Phase 2 và Phase 4) **bắt buộc** khởi tạo với `Workspace: "share"` (tạo working copy/worktree độc lập) để từng worker chạy `dotnet build` kiểm lỗi mà không khóa thư mục `obj/`/`bin/` của nhau trên Windows; Coordinator merge kết quả tại từng Gate.
4. **DI không xung đột ở Phase 4:** Mỗi subagent UI chỉ đăng ký vào 1 extension method cục bộ nằm trong chính thư mục feature của mình (`AddAuthHomeMobileViews`, `AddSchedulingMobileViews`, `AddTimetableMobileViews`, `AddGradesContactMobileViews`).
5. **Quy tắc Impeccable bắt buộc:** Mọi subagent sửa `.axaml` ở Phase 3–5 phải đọc trước `.agents/skills/impeccable/reference/craft-floor.md`, `android.md`, `ios.md`, `operate.md`.
6. **Chế độ thực thi:** Khuyến nghị dùng `invoke_subagent` (Coordinator giữ từng Gate). Nếu chạy qua `/swarm`, Coordinator phải nhúng đầy đủ các quy tắc đọc/sửa và lệnh build vào brief của từng worker vì swarm worker không tự nạp MCP/rules.

### Quy trình Git Branch, Sub-branch Review & Checkpoint Commits (Bắt buộc)
1. **Nhánh tổng cục bộ (Umbrella Branch):** Tạo nhánh `feat/mobile-android-ios` (không `git push`; để người dùng tự kiểm tra và tạo PR cuối cùng khi hoàn tất toàn bộ 6 Phase).
2. **Nhánh con theo từng Phase / Worker (Sub-branches):**
   - Mỗi Phase/Worker chạy trên nhánh con riêng (`feat/mobile-p0-design-spec`, `feat/mobile-p1a-contracts`, `feat/mobile-p1b-desktop-ui`, `feat/mobile-p2-heads`, `feat/mobile-p3-shell-primitives`, `feat/mobile-p4-auth-home`, `feat/mobile-p4-scheduling`, `feat/mobile-p4-timetable`, `feat/mobile-p4-grades-contact`, `feat/mobile-p5-audit-polish-ci`).
   - **Checkpoint commits:** Mỗi task con hoàn thành và pass `dotnet build` (+ `dotnet test` tương ứng) phải tạo ngay 1 commit theo chuẩn Conventional Commits trên sub-branch.
   - **Tự Review & Merge:** Tại mỗi Gate, Coordinator kiểm tra `git diff`, chạy kiểm chứng build/test trên sub-branch, rồi `git merge --no-ff` vào nhánh tổng `feat/mobile-android-ios` (xử lý merge tuần tự khi gom 2–4 nhánh song song ở Gate 2 và Gate 4).
3. **Chống commit nhầm thư mục/file cục bộ:** **Cấm tuyệt đối** dùng `git add .` hoặc `git add -A` (do repo hiện có các thư mục untracked như `.codex/`, `.agents/skills/`, `.github/agents/`, `.github/hooks/`, `.github/skills/`, `.impeccable/config.local.json`). Mọi checkpoint commit bắt buộc chỉ định đường dẫn tệp/thư mục nguồn tường minh.

---

### Lộ trình thực thi từng Phase

#### Phase 0 — Chuẩn hóa Design System & Brief (Tuần tự — 1 Subagent)
- **Subagent `design-spec-architect`** (`Workspace: "inherit"`):
  - Thực hiện quy trình `impeccable document` tạo `DESIGN.md` từ codebase hiện hữu + đặc tả semantic tokens mở rộng.
  - Tạo `.impeccable/surfaces/mobile-adaptive.md` khóa Size Classes (`Compact <600`, `Medium 600–839`, `Expanded >=840`), UX flow Mobile riêng, chuẩn touch target (48dp / 44pt), Safe Area & A11y.
- **Gate 0:** Coordinator duyệt `DESIGN.md` và `.impeccable/surfaces/mobile-adaptive.md`.

#### Phase 1 — Tách UI & Phụ thuộc Desktop (Tuần tự: Phase 1A → Phase 1B)
- **Phase 1A — Subagent `infra-contracts-decoupler`** *(Sở hữu: `CTUScheduler/Infrastructure/`, `CTUScheduler/AppServices/`, `CTUScheduler/Presentation/Services/`, `CTUScheduler/Presentation/Features/*/ViewModels/`, `CTUScheduler/App.axaml.cs`, `SharedPresentationServiceExtensions.cs`)*:
  - Tạo các abstraction mới tại Shared: `IExternalLauncherService`, `IFileExportService`, `IAppBootstrapService`, `ICrashReportPresenter`, `ITimetableViewFactory`, `IBackNavigationCoordinator`, `AssemblyVersionUpdateService`.
  - Gỡ `ProcessHelper.OpenUrl` khỏi `MainViewModel`, `ContactViewModel`, `LoginViewModel`; gỡ `explorer.exe` khỏi `ExcelExporterService`; gỡ `AdjustToContents()` khỏi `TimetableExcelBuilder`; gỡ `SpecialFolder.DesktopDirectory` khỏi `TimetableManagerViewModel` & `TimetableLayoutBaseViewModel`.
  - Sửa `CrashReportViewModel` (`OpenLogFolder` qua `IExternalLauncherService`; hỗ trợ ẩn `RestartApp` trên Mobile/Web), `ConnectivityService` (`https://`, `Pause()`/`Resume()`), `TimetablePreviewRenderer` (resolve view qua `ITimetableViewFactory` / `IViewLocator`), `App.axaml.cs` (font nhúng LiveCharts, bỏ `AttachDeveloperTools()`), bỏ `Scrutor` khỏi Shared DI.
- **Phase 1B — Subagent `desktop-ui-extractor`** *(Chạy sau Phase 1A — Sở hữu: `CTUScheduler/CTUScheduler.csproj`, `CTUScheduler.Desktop.UI/`, `CTUScheduler.Desktop/`, `CTU Scheduler.slnx`)*:
  - Tạo `CTUScheduler.Desktop.UI` (`net10.0`), di chuyển toàn bộ 21 `UserControl` Views + Desktop Styles + `DesktopLayoutTemplate` sang đây, cập nhật URI `avares://CTUScheduler.Desktop.UI/...`, tạo `AddDesktopUiViews()`.
  - Gỡ `Velopack` & `AvaloniaUI.DiagnosticsSupport` khỏi `CTUScheduler.csproj`; giữ `MainWindow`, `SplashScreenWindow`, `CrashReportWindow`, `UpdateView`, `VelopackUpdateService`, `DesktopExternalLauncherService`, `DesktopFileExportService`, `DesktopCrashReportPresenter` tại `CTUScheduler.Desktop`.
- **Gate 1:** `dotnet build "CTU Scheduler.slnx" -c Debug`, `dotnet build "CTU Scheduler.slnx" -c Release`, `dotnet test tests/CTUScheduler.Tests/CTUScheduler.Tests.csproj` (100% pass), smoke-test chạy `CTUScheduler.Desktop`.

#### Phase 2 — Pre-flight & Khởi tạo `CTUScheduler.Mobile.UI`, `.Android`, `.iOS`
- **Bước 2.0 — Pre-flight & Scaffold (Coordinator):**
  - Chạy lệnh kiểm tra ngoài sandbox (`BypassSandbox: true` trên Windows): `dotnet workload list`, kiểm tra `ANDROID_HOME` & `adb devices`. Nếu thiếu workload `android`, cài hoặc báo người dùng trước khi chạy tiếp.
  - Tạo khung rỗng `CTUScheduler.Mobile.UI` (`net10.0`), cập nhật `CTU Scheduler.slnx` và `Directory.Build.props` (nếu cần).
- **Bước 2.1 — 2 Subagent song song (`Workspace: "share"`):**
  - **`android-head-builder`** *(Sở hữu: `CTUScheduler.Android/`)*: `CTUScheduler.Android.csproj`, `MainActivity.cs` (edge-to-edge, BackRequested, `IActivatableLifetime`), `AndroidManifest.xml`, `file_paths.xml`, `AndroidExternalLauncherService`, `AndroidFileExportService`, `AndroidCrashReportPresenter`, `Theme.Android.axaml` khung ban đầu.
  - **`ios-head-builder`** *(Sở hữu: `CTUScheduler.iOS/`)*: `CTUScheduler.iOS.csproj`, `AppDelegate.cs`, `Info.plist`, `iOSExternalLauncherService`, `iOSFileExportService` (`UIActivityViewController` + iPad popover), `iOSCrashReportPresenter`, `Theme.iOS.axaml` khung ban đầu, cấu hình AOT/Trimming.
- **Gate 2:** Coordinator merge 2 worktree vào `CTU Scheduler.slnx`; build xanh `CTUScheduler.Desktop`, `CTUScheduler.Mobile.UI`, `CTUScheduler.Android`, `CTUScheduler.Tests`.

#### Phase 3 — Adaptive Primitives & Mobile Shells (Tuần tự — 1 Subagent)
- **Subagent `mobile-shell-primitives-builder`** *(Sở hữu: `CTUScheduler/Presentation/Shared/Behaviors/`, `Colors.axaml`, `CTUScheduler.Mobile.UI/Controls/`, `CTUScheduler.Mobile.UI/Styles/`, `CTUScheduler.Mobile.UI/Views/Shells/`, `Views/Shared/`)*:
  - Xây `WindowSizeClassBehavior`, `SafeAreaPaddingBehavior`, `KeyboardInsetBehavior` trong `CTUScheduler`; vá `SubTextColor` Light trong `Colors.axaml` (>= 4.5:1) và bổ sung semantic surface tokens.
  - Xây 4 Adaptive Controls (`AdaptiveNavigationShell`, `AdaptiveTopBar`, `AdaptiveSheet` bọc `Ursa.OverlayDrawer`, `SegmentedBar`) và hoàn thiện `Theme.Android.axaml` (M3) + `Theme.iOS.axaml` (HIG).
  - Code Cụm 1 & Cụm 6 nền: `SingleView`, `MainView`, `MainShellView`, `ConfirmDialogView`, `CrashReportView`, `PaginationView`, `AddMobileShellViews()`.
- **Gate 3:** Build `CTUScheduler.Mobile.UI` + `CTUScheduler.Android` + `CTUScheduler.Desktop`; chạy thử shell trên Android Emulator (Safe Area, Light/Dark, Back gesture, chuyển 4 tab).

#### Phase 4 — Triển khai toàn bộ Mobile Feature Views (4 Subagent song song trên `Workspace: "share"`)
Mỗi subagent tạo file trong thư mục feature riêng của `CTUScheduler.Mobile.UI/Views/Features/<Cluster>/`, tự viết extension `Add<Cluster>MobileViews()`, và tự chạy `dotnet build CTUScheduler.Mobile.UI/CTUScheduler.Mobile.UI.csproj` để xác nhận `x:CompileBindings`:
1. **`mobile-ui-auth-home`** *(Sở hữu: `Views/Features/Authentication/`, `Views/Features/Home/`)*: `LoginView`, `HomeView` (kèm thẻ nhanh/tap-to-expand Timeline, KHHT Cards, `RefreshContainer`).
2. **`mobile-ui-scheduling`** *(Sở hữu: `Views/Features/Scheduling/`)*: `SchedulingDialogView`, `SchedulingWizardView`, `SelectionView`, `FindCourseView` (Section Cards + thanh giỏ dính đáy + Bottom Sheet giỏ môn), `AvoidanceFilterView` (Bottom Sheet lưới lớn), `TimetableSchedulerView`.
3. **`mobile-ui-timetable`** *(Sở hữu: `Views/Features/TimetableManager/`, `Views/Features/TimetableRefactor/`, `ViewModels/MobileDayAgendaViewModel.cs`)*: `TimetableManagerView` (FAB Android / `+` iOS), `TimetableLayoutView` (Share ảnh PNG + Xuất Excel), `TimetableView` (Day-Agenda T2–CN dọc + Weekly Grid ngang + giữ `.preview`).
4. **`mobile-ui-grades-contact`** *(Sở hữu: `Views/Features/Grades/`, `Views/Features/Contact/`, `Views/Features/Setting/`)*: `GradesView` (KPI 2×2 + Segmented/Tabs), `GradeTranscriptListView` (Course Grade Cards), `GradeChartsView`, `ContactView`, `SettingView`.
- **Gate 4:** Coordinator merge 4 worktree, nối 4 hàm DI vào `MobileUiServiceExtensions.AddMobileUiViews()`, build toàn bộ solution (Desktop + Mobile.UI + Android + Tests) và smoke-test end-to-end trên Android Emulator.

#### Phase 5 — Impeccable Native Audit, Polish & CI/CD (Tuần tự)
1. **Subagent `impeccable-native-auditor`** *(Read-only — cô lập hoàn toàn việc đọc ảnh chụp)*:
   - Chụp Android Emulator (`adb exec-out screencap -p`: Light, Dark `uimode night yes`, `font_scale 1.3`, dọc/ngang, phone + tablet) và phân tích source `CTUScheduler.Mobile.UI` + `.Android` + `.iOS` theo `.agents/skills/impeccable/reference/audit.native.md`.
   - Trả về Coordinator báo cáo text gồm điểm 5 trục / 20 và danh sách lỗi `P0`–`P3`.
2. **Subagent `impeccable-polisher-ci`**:
   - Sửa toàn bộ `P0`/`P1`, chạy pass `/impeccable polish` (`AutomationProperties.Name`, trạng thái Loading/Empty/Error, chuyển động 150–250ms, Reduce Motion).
   - Thiết lập `.github/workflows/mobile-ci.yaml` build `Desktop` + `Mobile.UI` + `Android` (`ubuntu-latest`) + `iOS` (`macos-latest` Simulator/AOT check).
- **Gate 5 (Nghiệm thu):** Tái audit đạt >= 17/20, 0 lỗi `P0`/`P1`, `dotnet build` & `dotnet test` xanh toàn bộ.

---

## 5. Checklist Tiến độ

- [ ] **Phase 0:** `DESIGN.md` & `.impeccable/surfaces/mobile-adaptive.md`
- [ ] **Phase 1A & 1B:** Tách contracts, `CTUScheduler.Desktop.UI`, `CTUScheduler.Desktop` + Gate 1
- [ ] **Phase 2:** Pre-flight + tạo `CTUScheduler.Mobile.UI`, `CTUScheduler.Android`, `CTUScheduler.iOS` + Gate 2
- [ ] **Phase 3:** 4 Adaptive Controls, M3/HIG Themes & Mobile Shells + Gate 3
- [ ] **Phase 4:** 4 subagent song song hoàn thiện Mobile Feature Views + Gate 4
- [ ] **Phase 5:** Impeccable Native Audit (cô lập ảnh) + Polish + CI + Gate 5
