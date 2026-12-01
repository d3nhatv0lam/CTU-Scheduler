# Đặc tả Code Giao diện trong `CTUScheduler.Mobile.UI` (Cho Android & iOS)

Tài liệu này là hợp đồng kỹ thuật cho **Phase 3 & Phase 4** để triển khai toàn bộ **23 Views** trong `CTUScheduler.Mobile.UI`, dùng chung 100% ViewModels từ `CTUScheduler` và biên dịch kiểm tra `x:CompileBindings="True"` ngay trên Windows.

> **Lưu ý về đường dẫn tham chiếu Desktop:** Sau Phase 1B, các View Desktop gốc nằm tại `CTUScheduler.Desktop.UI/Views/...` (trước Phase 1B nằm tại `CTUScheduler/Presentation/...`). Bảng dưới đây cung cấp sẵn đường dẫn đích sau Phase 1B cùng chữ ký thật của ViewModel để worker ở Phase 4 code chính xác mà không phải đi tìm lại file.

---

## 1. Hợp đồng Chữ ký ViewModel (Đã xác minh từ Source)

Mọi ViewMobile phải bật `x:CompileBindings="True"` và `x:DataType="vm:..."` khớp chính xác các property/command sau:

| ViewModel | Properties chính (`Mode`) | Commands & Interactions |
|---|---|---|
| `MainViewModel` | `Router` (`RoutingState`), `WindowTitle`, `ViewContext` | `OpenGithubRepoCommand` *(Nối `RoutedViewHost.Router`)* |
| `MainShellViewModel` | `NavigationItems` (4 mục), `SelectedItem` (`TwoWay`), `UserName`, `UserMSSV`, `Title`, `AppVersion`, `Router` | `LogoutCommand` |
| `LoginViewModel` | `UserName` (`TwoWay`), `Password` (`TwoWay`), `IsSaveUsername` (`TwoWay`), `IsLoadedTeachingPlan` | `SignInCommand`, `LoadTeachingPlanCommand`, `OpenTeachingPlanCommand` |
| `HomeViewModel` | `RegistrationInfo` (`RegistrationInformation?`), `PlannedCourses`, `TuitionFee`, `TeachingPlan`, `TimelineViewModel`, `IsLoadingRegistrationInfo`, `IsLoadingPlannedCourses`, `IsLoadingTuitionFee` | `LoadPlannedCoursesCommand`, `LoadTuitionFeeCommand` *(kế thừa `SyncSessionCommand`)* |
| `TimetableManagerViewModel` | `TimetableLayouts` (`ReadOnlyObservableCollection<TimetableEditorViewModel>`), `TimetableLayoutsCount`, `IsEmptyTimetableLayouts`, `IsExpiredSaved`, `LastSaved`, `HasSelectedTimetable` | `ShowAddCourseDialogCommand`, `LoadScheduleCommand`, `SaveScheduleCommand`, `ReloadAllTimetableCommand`, `ExportSelectedTimetablesCommand`, `DeleteSelectedTimetablesCommand`, `ShowTimetableDetailsCommand` |
| `TimetableLayoutBaseViewModel` | `Name`, `TempName` (`TwoWay`), `SubjectsCount`, `TotalCredits`, `LastUpdated`, `VisualizerVM`, `IsSelected`, `PreviewImage`, `HasFullSections`, `FullSectionsWarningText`, `IsEditing` | `CopyToClipboardCommand` *(Mobile xử lý thành Share ảnh)*, `ExportToExcelCommand`, `StartEditCommand`, `SaveCommand`, `CancelCommand`, `CopyToClipboardInteraction` (`Interaction<Unit, bool>`) |
| `TimetableViewModel` | `ScheduleCells` (`ReadOnlyObservableCollection<ScheduleCellUi>`), `UnscheduledCourses` (`ReadOnlyObservableCollection<ScheduleGroupCellShared>`) | *(Không có command; dùng kèm `MobileDayAgendaViewModel` bọc ở Mobile)* |
| `SchedulingDialogViewModel` | `Router`, `IsSelectionMode` | `CloseDialogCommand` *(Lắng nghe `IHaveCloseInteraction<Unit>`)* |
| `SchedulingWizardViewModel` | `StepsVM`, `CurrentWizardStep`, `BtnNextContent`, `CurrentStepIndex`, `IsLoading` | `NavigateNextCommand`, `NavigateBackCommand`, `LoadStepsCommand`, `CloseInteraction` |
| `SelectionViewModel` | `UrlPathSegment` | `ManualSelectionCommand`, `QuickSelectionCommand` |
| `FindCourseViewModel` | `TxtInputCourseKey` (`TwoWay`), `IsOpenQuickSelectPopup`, `ShowOnlyAvailableSections` (`TwoWay`), `SelectedQuickSelectDmhpCourse`, `SearchedCourse`, `SearchedCourseSections`, `FilteredCourseSections`, `QuickSelectCourses`, `IsSelectAllChecked`, `Courses` | `SearchCommand`, `AddCoursesCommand`, `TreeRemoveCourseCommand`, `TreeRemoveSectionCommand`, `ToggleSelectAllCommand` |
| `AvoidanceFilterViewModel` | `Cells` (`21` ô theo 3 buổi × 7 thứ), `HasActiveFilters`, `SummaryText`, `IsWeekendPresetActive`, `IsEveningPresetActive`, `ActiveSlotsCount` | `ClearAllCommand`, `ToggleWeekendPresetCommand`, `ToggleEveningPresetCommand`, `ToggleDayCommand`, `ToggleTimeCommand` |
| `TimetableSchedulerViewModel` | `Presets`, `SelectedPreset` (`TwoWay`), `SchedulingCourseCoordinatorVM`, `PaginationTimeTableViewModel`, `AvoidanceFilterVM`, `HasNoResults` | `GenerateTimeTableCommand`, `CancelGenerationCommand`, `ShowTimetableDetailsCommand` |
| `GradesViewModel` | `Transcript`, `CumulativeGpaDisplay`, `TotalCreditsDisplay`, `ConductScoreDisplay`, `GradedCourseCountDisplay`, `LastUpdatedDisplay`, `IsInitialLoading`, `HasNoTranscriptData`, `SelectedTabIndex` (`TwoWay`), `TranscriptListViewModel`, `ChartsViewModel` | `ReloadGradesCommand` |
| `GradeTranscriptListViewModel` | `SearchText` (`TwoWay`), `SelectedSemester` (`TwoWay`), `HideAdvisoryCourses` (`TwoWay`), `SemesterOptions`, `SemesterGroups`, `IsEmptyFilterResult` | *(Binding reactive tự lọc)* |
| `GradeChartsViewModel` | `IsDistributionByCredits` (`TwoWay`), `SelectedCourseFilter` (`TwoWay`), `CourseFilterOptions`, `GpaSeries`/`XAxes`/`YAxes`/`HasGpaData`, `CreditSeries`/`HasCreditData`, `DistributionSeries`/`HasDistributionData`, `ConductSeries`/`HasConductData`, `CourseScoreSeries`/`HasCourseScoreData`, `CourseChartHeight` | *(LiveChartsCore series bindings)* |
| `ContactViewModel` | `Contributors` (`ContributorViewModel` + `SocialLinkItem`) | `OpenUrlCommand` (`ReactiveCommand<string, Unit>`) |
| `ConfirmDialogViewModel` | `Title`, `Message`, `ConfirmText`, `CancelText`, `IsDestructive`, `ShowDoNotAskAgain`, `DoNotAskAgain` (`TwoWay`) | `AcceptCommand`, `CancelCommand` |
| `CrashReportViewModel` | `IsFatal`, `HeaderTitle`, `HeaderSubtitle`, `ErrorDetailsText`, `MuteThisError` (`TwoWay`), `CopyButtonText`, `CanRestartApp` | `CopyErrorCommand`, `OpenLogFolderCommand`, `RestartAppCommand`, `CloseCommand` |

### Bảo toàn Code-behind đặc thù từ Desktop
- **`LoginView`:** Chuyển 4 dòng `this.Bind`/`BindCommand` trong `LoginView.axaml.cs:22-26` thành compiled `{Binding}` ngay trong AXAML; nối phím `Enter`/`ImeAction` ở ô `Password` gọi `SignInCommand`.
- **`HomeView`:** Giữ định dạng chuỗi `RegistrationInfo` (từ `HomeView.axaml.cs:17-21`) bằng `FuncValueConverter` dùng chung hoặc `OneWayBind` trong code-behind.
- **`TimetableLayoutView`:** Đăng ký `CopyToClipboardInteraction.RegisterHandler(...)` trong `WhenActivated`: render `TimetableLayoutView` ẩn (`1600×1000`) ra PNG bytes qua `ControlRendererService` rồi gọi `IFileExportService.ExportImageAsync(...)` mở Native Share Sheet, sau đó `context.SetOutput(true/false)`.

---

## 2. Đặc tả chi tiết toàn bộ 23 Views trong `CTUScheduler.Mobile.UI`

### Cụm 1 — Root & Shell (`Views/Shells/` — Phase 3)
1. **`SingleView` (`MainViewModel`):** Gắn `ViewContextBehavior`, `SafeAreaPaddingBehavior`, `KeyboardInsetBehavior`, `WindowSizeClassBehavior`; hiển thị lớp phủ Bootstrap nhẹ trong khi `IAppBootstrapService.InitializeAsync` chạy (thay `SplashScreenWindow`). Không render titlebar Desktop.
2. **`MainView` (`MainViewModel`):** `<Panel>` chứa `<rxui:RoutedViewHost Router="{Binding Router}" />` + `<u:OverlayDialogHost HostId="{x:Static ids:DialogIds.Root}" />` + `<behaviors:RefreshOnResizeBehavior />`.
3. **`MainShellView` (`MainShellViewModel`):** Dùng `AdaptiveNavigationShell` + `AdaptiveTopBar`:
   - **Thứ tự điều hướng & Trang mở đầu trên Mobile:** Đưa **`Học phần / Thời khóa biểu` (`TimetableManagerViewModel`) làm tab số 1 mở đầu ngay sau khi đăng nhập** (Desktop vẫn giữ `Trang chủ` mở đầu qua tham số/strategy khởi tạo trong `MainShellViewModel` để không nhân bản ViewModel). Thứ tự 4 tab trên Mobile: `Học phần` → `Trang chủ` → `Kết quả học tập` → `Liên hệ`.
   - `Compact` (`<600`): Bottom Bar 4 mục (`ItemsSource="{Binding NavigationItems}"`, `SelectedItem="{Binding SelectedItem, Mode=TwoWay}"`) — Android M3 pill `80dp` vs iOS Tab Bar `49pt` hairline; nút Avatar ở góc phải mở **Account AdaptiveSheet** (`UserName`, `UserMSSV`, Theme Toggle, `OpenGithubRepoCommand`, `LogoutCommand`, `AppVersion`).
   - `Medium` (`600–839`): Navigation Rail `76dp` bên trái.
   - `Expanded` (`>=840`): `SplitView` (`CompactInline`).

---

### Cụm 2 — Authentication & Home (`Views/Features/Authentication/`, `Home/` — Phase 4 Worker 1)
4. **`LoginView` (`LoginViewModel`):** *(Desktop ref: `CTUScheduler.Desktop.UI/Views/Features/Authentication/LoginView.axaml`)*
   - `Compact`: 1 cột trong `ScrollViewer` bám `KeyboardInsetBehavior`; Logo CTU `72×72dp`, tên `CTU Scheduler`, nhãn miễn trừ bắt buộc *"Dự án NCKH sinh viên — không phải sản phẩm chính thức của ĐHCT"*; ô MSSV, ô Mật khẩu (nút hiện/ẩn chạm `>=44–48dp`), CheckBox "Lưu MSSV", nút **Đăng nhập** toàn chiều rộng (có spinner inline khi `SignInCommand.IsExecuting`), nút **Xem kế hoạch giảng dạy PDF** (`OpenTeachingPlanCommand`).
   - `Medium`/`Expanded`: 2 cột cân đối giống Desktop.
5. **`HomeView` (`HomeViewModel`):** *(Desktop ref: `CTUScheduler.Desktop.UI/Views/Features/Home/HomeView.axaml`)*
   - Bọc trong `RefreshContainer` (`LoadPlannedCoursesCommand` / `SyncSessionCommand`).
   - `Compact` 1 cột card:
     - **Thẻ Đợt đăng ký (`RegistrationInfo`)**: 3 badge gọn (Học kỳ, Năm học, Tín chỉ tối đa).
     - **Mốc thời gian (`TimelineControl`)**: Chạm từng mốc mở chi tiết inline hoặc `AdaptiveSheet` (bỏ `ToolTip` hover).
     - **Học phí (`TuitionFee`)**: Số tiền nổi bật + hạn nộp + badge trạng thái.
     - **Danh sách KHHT (`PlannedCourses` + `ItemsRepeater`)**: Card từng môn (Tên môn wrap, Mã, Số TC, Học kỳ, Badge trạng thái ĐK) thay bảng 7 cột.
   - `Medium`/`Expanded`: 2 cột. Có đủ Skeleton/Loading, Empty, Error + nút Thử lại.

---

### Cụm 3 — Timetable Manager & Viewer (`Views/Features/TimetableManager/`, `TimetableRefactor/` — Phase 4 Worker 3)
6. **`TimetableManagerView` (`TimetableManagerViewModel`):** *(Desktop ref: `CTUScheduler.Desktop.UI/Views/Features/TimetableManager/TimetableManagerView.axaml`)*
   - Là **màn hình mở đầu ngay sau khi đăng nhập trên Mobile**: ưu tiên hiển thị nổi bật TKB đang có (thẻ preview lớn rõ ràng, chạm mở ngay xem lịch theo ngày / toàn tuần) để sinh viên tra cứu lịch học tức thì.
   - Bọc `RefreshContainer` (`ReloadAllTimetableCommand`), dùng `ItemsRepeater` thẻ full-width (`Compact`) / 2–3 cột (`Medium`/`Expanded`) — bỏ kích thước cứng `Width="260" Height="248"`.
   - Hành động tạo TKB (`ShowAddCourseDialogCommand`): **1 FAB** góc dưới-phải trên Android (`Theme.Android.axaml`) ↔ **Nút `+`** trên Top Bar trên iOS (`Theme.iOS.axaml`).
   - Khi `HasSelectedTimetable`: Contextual Top Bar với **Xuất Excel** (`ExportSelectedTimetablesCommand`) + **Xóa** (`DeleteSelectedTimetablesCommand`).
   - Empty State hướng dẫn tạo phương án TKB đầu tiên.
7. **`TimetableLayoutView` (`TimetableLayoutBaseViewModel`):** *(Desktop ref: `CTUScheduler.Desktop.UI/Views/Features/TimetableRefactor/TimetableLayoutView.axaml`)*
   - Header: Nút Đóng/Back + Tên TKB + Sửa tên inline (`StartEditCommand` / `SaveCommand` / `CancelCommand`).
   - Thanh hành động: **"Chia sẻ ảnh"** (`CopyToClipboardCommand` → Native Share Sheet) & **"Xuất Excel"** (`ExportToExcelCommand`), bỏ tooltip `Ctrl+V`.
   - Nội dung chính (`TimetableView`) + khối danh sách học phần & Tổng tín chỉ dạng `SegmentedBar` tab hoặc cuộn bên dưới trên `Compact` (2 cột trên `Expanded`).
8. **`TimetableView` (`TimetableViewModel` + `MobileDayAgendaViewModel` mỏng):** *(Desktop ref: `CTUScheduler.Desktop.UI/Views/Features/TimetableRefactor/TimetableView.axaml`)*
   - **Giữ nguyên chế độ `.preview`:** Lưới 7 cột tĩnh ẩn `.detail` để `TimetablePreviewRenderer` render thumbnail cho `TimetableManagerView` & `TimetableSchedulerView`.
   - **`Compact` + `Portrait`:** Mặc định **Day-Agenda View** (dùng `MobileDayAgendaViewModel` lọc `ScheduleCells` theo thứ đã chọn): `SegmentedBar` chọn Thứ 2 → CN + danh sách thẻ tiết học theo giờ + khối "Môn chưa có lịch" (`UnscheduledCourses`), kèm nút chuyển nhanh **"Xem lưới cả tuần"** (lưới 7 cột cuộn ngang mượt).
   - **`Landscape` / `Medium` / `Expanded`:** Lưới 7 cột chuẩn.

---

### Cụm 4 — Scheduling Wizard (`Views/Features/Scheduling/` — Phase 4 Worker 2)
9. **`SchedulingDialogView` (`SchedulingDialogViewModel`):** Mở Full-Screen (`OverlayDialog` toàn màn hình trên `Compact`, respetar SafeArea).
10. **`SchedulingWizardView` (`SchedulingWizardViewModel`):** Top Bar (Back/Đóng + Bước X/Y) + `RoutedViewHost` giữa + Bottom Action Bar (Quay lại / Tiếp theo / Hoàn thành bám trên Safe Area).
11. **`SelectionView` (`SelectionViewModel`):** 2 thẻ lớn chọn *Xếp lịch nhanh* (`QuickSelectionCommand`) vs *Tự chọn thủ công* (`ManualSelectionCommand`), xếp dọc ở `Compact`, 2 cột ở `Medium`/`Expanded`.
12. **`FindCourseView` (`FindCourseViewModel`):** *(Desktop ref: `CTUScheduler.Desktop.UI/Views/Features/Scheduling/Steps/FindCourseView.axaml`)*
    - `Compact`: Thanh tìm kiếm full-width + chọn nhanh từ KHHT (`QuickSelectCourses`) + Filter "Chỉ hiện lớp còn chỗ" (`ShowOnlyAvailableSections`) + `ItemsRepeater` **Section Cards** (checkbox `>=48dp/44pt`, sĩ số, lịch học từng buổi, GV) + **Thanh giỏ học phần dính đáy** (chạm mở `AdaptiveSheet` hiển thị `Courses`, gỡ môn/nhóm qua `TreeRemoveCourseCommand`/`TreeRemoveSectionCommand`).
    - `Expanded`: 2 cột như Desktop.
13. **`AvoidanceFilterView` (`AvoidanceFilterViewModel`):** Mở dạng `AdaptiveSheet` từ đáy toàn chiều rộng; lưới 3 buổi × 7 thứ (`Cells`) có ô chạm `>=44–48dp`, nút preset cuối tuần/tối + Đặt lại + Áp dụng.
14. **`TimetableSchedulerView` (`TimetableSchedulerViewModel`):** Thanh chọn `Presets` + nút mở `AvoidanceFilterView` (`SummaryText`) + nút Tạo TKB (`GenerateTimeTableCommand`, có nút Hủy) + danh sách preview 1 cột (`Compact`) / 2–3 cột (`Medium`/`Expanded`) + `PaginationView` + chạm xem chi tiết (`ShowTimetableDetailsCommand`).

---

### Cụm 5 — Academic Grades (`Views/Features/Grades/` — Phase 4 Worker 4)
15. **`GradesView` (`GradesViewModel`):** Bọc `RefreshContainer` (`ReloadGradesCommand`), lưới KPI **2×2** (`Compact`) / 4 cột (`Expanded`), `SegmentedBar` chuyển `SelectedTabIndex` (*Bảng điểm* ↔ *Biểu đồ*).
16. **`GradeTranscriptListView` (`GradeTranscriptListViewModel`):** Thanh tìm kiếm full-width + nút chọn Học kỳ mở `AdaptiveSheet` (thay `TreeComboBox`) + Switch "Ẩn môn cố vấn" (`HideAdvisoryCourses`) + `ItemsRepeater` **Course Grade Cards** gom theo `SemesterGroups` (điểm chữ badge màu `GradeLetterToBrushConverter`, điểm hệ 10/4). Giữ dạng bảng ở `Expanded`.
17. **`GradeChartsView` (`GradeChartsViewModel`):** Xếp **1 cột** (`Compact`) / 2 cột (`Expanded`) các biểu đồ `LiveChartsCore`, chiều cao `240–280dp`, margin cuộn dọc an toàn; nút chọn học kỳ biểu đồ điểm môn mở Sheet.

---

### Cụm 6 — Shared Views, Dialogs & Utilities (`Views/Shared/`, `Contact/`, `Setting/` — Phase 3 & Phase 4 Worker 4)
18. **`ConfirmDialogView` (`ConfirmDialogViewModel`):** Bố cục thích ứng Android M3 Dialog vs iOS Alert (nút `IsDestructive` đỏ rõ, checkbox `DoNotAskAgain`).
19. **`CrashReportView` (`CrashReportViewModel`):** Tách từ `CrashReportWindow`, mở qua `OverlayDialog` + `ICrashReportPresenter`; nút Sao chép lỗi (`CopyErrorCommand`), ẩn `RestartAppCommand` khi `!CanRestartApp`, nút Chia sẻ log.
20. **`PaginationView` (`IPaginationViewModel`):** Stepper cảm ứng gọn (`< Trang X / Y >`) với nút `>=44–48dp`.
21. **`TimelineControl`:** Giữ tại `CTUScheduler`, tinh chỉnh padding & `Tapped` detail trên màn hình hẹp.
22. **`ContactView` (`ContactViewModel`):** Card đóng góp xếp dọc avatar `88–96dp` ở `Compact`, nút liên kết mạng xã hội `>=44–48dp` (`OpenUrlCommand`), kèm link Form góp ý & Điều khoản sử dụng.
23. **`SettingView` (`SettingViewModel`):** Khung Grouped Inset List (iOS) / M3 Preference List (Android) sẵn sàng khi bật tab Cài đặt.

---

## 3. Tách Hàm Đăng ký DI theo Cụm (Chống Xung đột ở Phase 4)

Thay vì 4 worker cùng sửa 1 file DI, mỗi cụm viết 1 extension method riêng trong thư mục của mình và Coordinator nối lại trong `MobileUiServiceExtensions.AddMobileUiViews()`:

| Cụm / Worker | Extension Method & File đích | Các `IViewFor<TViewModel>` được đăng ký |
|---|---|---|
| Phase 3 (`mobile-shell-primitives-builder`) | `AddMobileShellViews()` tại `CTUScheduler.Mobile.UI/Views/Shells/ShellViewsRegistration.cs` | `SingleView`, `MainView`, `MainShellView`, `ConfirmDialogView`, `CrashReportView`, `PaginationView` |
| Phase 4.1 (`mobile-ui-auth-home`) | `AddAuthHomeMobileViews()` tại `CTUScheduler.Mobile.UI/Views/Features/Authentication/AuthHomeViewsRegistration.cs` | `LoginView`, `HomeView` |
| Phase 4.2 (`mobile-ui-scheduling`) | `AddSchedulingMobileViews()` tại `CTUScheduler.Mobile.UI/Views/Features/Scheduling/SchedulingViewsRegistration.cs` | `SchedulingDialogView`, `SchedulingWizardView`, `SelectionView`, `FindCourseView`, `AvoidanceFilterView`, `TimetableSchedulerView` |
| Phase 4.3 (`mobile-ui-timetable`) | `AddTimetableMobileViews()` tại `CTUScheduler.Mobile.UI/Views/Features/TimetableManager/TimetableViewsRegistration.cs` | `TimetableManagerView`, `TimetableLayoutView` (`LayoutBase`/`Preview`/`Editor`), `TimetableView`, `ITimetableViewFactory`, `MobileLayoutTemplate`, `MobileDayAgendaViewModel` |
| Phase 4.4 (`mobile-ui-grades-contact`) | `AddGradesContactMobileViews()` tại `CTUScheduler.Mobile.UI/Views/Features/Grades/GradesContactViewsRegistration.cs` | `GradesView`, `GradeTranscriptListView`, `GradeChartsView`, `ContactView`, `SettingView` |

---

## 4. Quy trình Kiểm thử & Impeccable Native Audit (Phase 5 — Cô lập ảnh chụp)

Để tránh phình ngữ cảnh và giữ tốc độ phản hồi của Coordinator, **toàn bộ thao tác đọc/phân tích file `.png` ảnh chụp màn hình được thực hiện khép kín bên trong subagent `impeccable-native-auditor`**, chỉ trả về Coordinator báo cáo dạng text:

1. **Android Emulator / Thiết bị thật:**
   ```bash
   dotnet build CTUScheduler.Android/CTUScheduler.Android.csproj -t:Run
   adb exec-out screencap -p > artifacts/mobile-audit/android-light.png
   adb shell cmd uimode night          # ghi lại trạng thái cũ
   adb shell settings get system font_scale
   adb shell cmd uimode night yes
   adb shell settings put system font_scale 1.3
   adb exec-out screencap -p > artifacts/mobile-audit/android-dark-130.png
   ```
   *(Khôi phục `uimode` và `font_scale` về trạng thái cũ sau khi chụp; chụp thêm 1 máy tablet emulator và chế độ xoay ngang).*
2. **iOS Simulator (trên macOS / GitHub Actions `macos-latest`):**
   ```bash
   dotnet build CTUScheduler.iOS/CTUScheduler.iOS.csproj -c Release -r iossimulator-arm64
   xcrun simctl io booted screenshot artifacts/mobile-audit/ios-light.png
   xcrun simctl ui booted appearance dark
   xcrun simctl io booted screenshot artifacts/mobile-audit/ios-dark.png
   ```
3. **Ngưỡng nghiệm thu (`audit.native.md`):** Tổng điểm `>= 17/20` trên 5 trục (*Accessibility, Performance, Appearance & Theming, Platform Conformance, Adaptivity*), **0 lỗi `P0`**, **0 lỗi `P1`**.
