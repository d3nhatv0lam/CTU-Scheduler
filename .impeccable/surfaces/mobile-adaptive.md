# Surface Brief: Mobile Adaptive (`CTUScheduler.Mobile.UI`)

- **Mode:** `Operate` (tác vụ học vụ, xếp lịch, đối chiếu điểm và học phí — theo `.agents/skills/impeccable/reference/operate.md`)
- **Platform:** `adaptive` (Android Material 3 + iOS HIG trên cùng thư viện `CTUScheduler.Mobile.UI` qua `Theme.Android.axaml` và `Theme.iOS.axaml`)
- **Product Anchor:** Tuân thủ [PRODUCT.md](../../PRODUCT.md) và [DESIGN.md](../../DESIGN.md); hỗ trợ Light & Dark mode ngang hàng, tiếng Việt `vi-VN`, hoạt động thuần client và luôn giữ rõ miễn trừ *"Dự án NCKH sinh viên — không phải sản phẩm chính thức của ĐHCT"*.

---

## 1. Window Size Classes, Safe Area & Back Navigation

Toàn bộ bố cục thích ứng dựa trên `WindowSizeClassBehavior` (gắn lớp CSS theo kích thước thực tế, **không** kiểm tra tên thiết bị):

| Trục / Behavior | Quy ước khóa chuẩn | Hành vi áp dụng |
|---|---|---|
| **Size Class `compact`** | `Width < 600` | Điện thoại dọc: bố cục 1 cột, Bottom Navigation Bar 4 mục, tác vụ phụ mở `AdaptiveSheet` từ đáy, `TimetableView` mặc định Day-Agenda. |
| **Size Class `medium`** | `600 <= Width < 840` | Tablet nhỏ / điện thoại ngang: Navigation Rail `76dp` bên trái, danh sách thẻ 2 cột, `TimetableView` hiển thị lưới 7 cột. |
| **Size Class `expanded`** | `Width >= 840` | Tablet lớn: `SplitView` (`CompactInline`), khôi phục bố cục 2 cột tìm môn + giỏ học phần (`FindCourseView`), `AdaptiveSheet` tự chuyển Modal/Side Drawer. |
| **Orientation & Platform Tags** | `portrait` / `landscape`, `platform-android`, `platform-ios` | Xoay ngang ở điện thoại tự chuyển `TimetableView` sang lưới 7 cột; nạp đúng skin Material 3 hoặc iOS HIG. |
| **`SafeAreaPaddingBehavior`** | Bám `TopLevel.InsetsManager.SafeAreaPadding` & `SafeAreaChanged` | Đệm an toàn cho status bar, notch, Dynamic Island và home indicator; không để control chạm mép hệ thống. |
| **`KeyboardInsetBehavior`** | Bám `TopLevel.InputPane.StateChanged` & `OccludedRect` | Tự động đệm đáy cho `ScrollViewer` ở `LoginView`, `FindCourseView`, `GradeTranscriptListView` khi bàn phím ảo mở. |

### Thứ tự ưu tiên xử lý Back (`IBackNavigationCoordinator`)
1. Đóng `OverlayDialog` hoặc `AdaptiveSheet` đang mở trên cùng.
2. Lùi bước trong `SchedulingWizardViewModel` nếu `CurrentStepIndex > 0`.
3. Gọi `Router.NavigateBack` trên stack điều hướng hiện tại.
4. Trả quyền điều hướng về hệ điều hành (Android thu nhỏ/thoát hoặc predictive Back; iOS giữ nguyên cử chỉ edge-swipe back từ mép trái, không bao giờ ghi đè hoặc che khuất).

---

## 2. 4 Adaptive Controls (`CTUScheduler.Mobile.UI/Controls/`)

| Control | Trách nhiệm lõi | Khác biệt `Theme.Android.axaml` (M3) vs `Theme.iOS.axaml` (HIG) |
|---|---|---|
| **`AdaptiveNavigationShell`** | Đổi cấu trúc điều hướng theo Size Class (`Compact` Bottom Bar ↔ `Medium` Rail `76dp` ↔ `Expanded` `SplitView`). | **Android:** M3 Navigation Bar (`80dp` + bottom inset), pill active bo `16dp`, icon `24dp` + label `12sp`.<br>**iOS:** Tab Bar (`49pt` + bottom inset), viền trên hairline `0.5pt`, icon + label tint `PrimaryBrush`. |
| **`AdaptiveTopBar`** | Thanh ngữ cảnh đầu màn hình + nút Avatar mở Account `AdaptiveSheet` (`UserName`, `UserMSSV`, Theme Toggle, GitHub, `LogoutCommand`, `AppVersion`). | **Android:** M3 Top App Bar `64dp` căn trái.<br>**iOS:** Large Title ở màn hình cấp 1 thu gọn về inline khi cuộn; màn hình con giữ inline + Back chevron chuẩn. |
| **`AdaptiveSheet`** *(bọc `Ursa.OverlayDrawer`)* | Khay tác vụ phụ cho giỏ môn (`FindCourseView`), lọc tránh tiết (`AvoidanceFilterView`), chọn học kỳ (`GradeTranscriptListView`), chi tiết mốc thời gian (`HomeView`), tài khoản. | **Android (`Compact`):** Trượt từ đáy, bo 2 góc trên `28dp` + drag handle.<br>**iOS (`Compact`):** Bo góc `14pt` + grabber, cho phép vuốt đóng.<br>**`Expanded`:** Tự chuyển Modal/Side Drawer không bè ngang. |
| **`SegmentedBar`** | Chuyển Thứ 2–CN ở `TimetableView` (Day-Agenda) và chuyển tab *Bảng điểm* ↔ *Biểu đồ* ở `GradesView`. | **Android:** Filter Chips / M3 Tabs.<br>**iOS:** Segmented Control nền nhóm có pill trượt. |

---

## 3. Điều hướng Mobile & UX Flow Đặc thù

### Thứ tự điều hướng chính trên Mobile
Khác với Desktop mở mặc định tại `Trang chủ`, trên Mobile tab **`Học phần` (`TimetableManagerViewModel`)** được đặt làm **tab số 1 mở đầu ngay sau khi đăng nhập** để sinh viên tra cứu lịch học và các phương án TKB tức thì:

1. **Học phần** (`TimetableManagerViewModel`) — Màn hình mở đầu sau đăng nhập.
2. **Trang chủ** (`HomeViewModel`) — Đợt đăng ký, mốc thời gian, học phí, KHHT.
3. **Kết quả học tập** (`GradesViewModel`) — KPI 2×2, bảng điểm và biểu đồ.
4. **Liên hệ** (`ContactViewModel`) — Thông tin nhóm NCKH, góp ý, điều khoản.

*(Chiến lược thay đổi thứ tự tab dùng tham số/strategy khởi tạo trong `MainShellViewModel`, không nhân bản ViewModel).*

### Khác biệt UX Flow cốt lõi (Desktop → Mobile)
- **Kéo-để-làm-mới (`RefreshContainer`):** Gắn tại `HomeView` (`LoadPlannedCoursesCommand` / `SyncSessionCommand`), `TimetableManagerView` (`ReloadAllTimetableCommand`) và `GradesView` (`ReloadGradesCommand`).
- **Danh sách thẻ ảo hóa (`ItemsRepeater` Cards):** Thay thế hoàn toàn `DataGrid` tại `HomeView` (KHHT), `FindCourseView` (Section Cards), `GradeTranscriptListView` (Course Grade Cards gom theo `SemesterGroups`) và `TimetableManagerView` (bỏ kích thước cứng `Width="260" Height="248"`).
- **Chạm mở Sheet thay Hover `ToolTip`:** Các mốc trên `TimelineControl` (`HomeView`) mở chi tiết inline hoặc qua `AdaptiveSheet` khi chạm.
- **`FindCourseView` một tay (`Compact`):** Thanh tìm kiếm full-width + chọn nhanh KHHT (`QuickSelectCourses`) + lọc "Chỉ hiện lớp còn chỗ" (`ShowOnlyAvailableSections`) + Section Cards có checkbox `>= 44–48dp` + **thanh tóm tắt giỏ môn dính đáy** chạm để mở `AdaptiveSheet` quản lý `Courses` (`TreeRemoveCourseCommand` / `TreeRemoveSectionCommand`).
- **`AvoidanceFilterView`:** Mở dạng `AdaptiveSheet` toàn chiều rộng với lưới 3 buổi × 7 thứ có kích thước ô chạm `>= 44–48dp`, kèm preset cuối tuần / buổi tối.
- **`TimetableView` (Day-Agenda vs Weekly Grid):**
  - `Compact + Portrait` mặc định hiển thị **Day-Agenda View** (lọc theo thứ qua `MobileDayAgendaViewModel` + `SegmentedBar` T2–CN + khối `UnscheduledCourses`), kèm nút chuyển nhanh **"Xem lưới cả tuần"** (7 cột cuộn ngang).
  - `Landscape` / `Medium` / `Expanded` hiển thị lưới 7 cột chuẩn.
  - Bảo toàn chế độ `.preview` cho `TimetablePreviewRenderer`.
- **Xuất & Chia sẻ qua Native Share Sheet:** Thay luồng lưu thẳng `DesktopDirectory` / `explorer.exe` / tooltip `Ctrl+V` bằng nút **Chia sẻ ảnh** (`CopyToClipboardCommand` render `1600×1000` PNG qua `IFileExportService.ExportImageAsync`) và **Xuất Excel** (`ExportToExcelCommand` gọi Native Share Sheet).

---

## 4. Bảng đối chiếu Chuẩn Nền tảng: Android Material 3 vs iOS HIG

| Tiêu chí | Android (`Theme.Android.axaml` — Material 3) | iOS (`Theme.iOS.axaml` — HIG) |
|---|---|---|
| **Touch target tối thiểu** | **48 × 48 dp**, khoảng cách tối thiểu `8 dp` giữa hai mục kề nhau. | **44 × 44 pt**, có khoảng thở rõ giữa các nút chạm. |
| **Hành động Tạo mới (TimetableManager)** | **1 FAB duy nhất** ở góc dưới-phải (`ShowAddCourseDialogCommand`). | **Nút `+` trên Top Bar góc trên-phải** (tuyệt đối không mang FAB Android sang iOS). |
| **Điều hướng `Compact`** | Navigation Bar `80dp` + bottom inset, pill active `16dp`. | Tab Bar `49pt` + bottom inset, hairline trên `0.5pt`, tint `PrimaryBrush`. |
| **Elevation & Bề mặt** | Tonal Surface Elevation (`SurfacePrimary` / `SurfaceTonal`), hạn chế drop shadow đại trà. | Semantic Surfaces + Hairline dividers (`0.5–1pt`), nhóm list gọn. |
| **Top Bar & Tiêu đề** | M3 Top App Bar `64dp` căn trái. | Large Title ở cấp 1 thu gọn khi cuộn + Back inline + edge-swipe back. |
| **Dialog & Thông báo tạm** | M3 Dialog cho xác nhận; Snackbar nằm phía trên Navigation Bar. | iOS Alert (`IsDestructive` đỏ rõ); Toast/Banner dưới Safe Area trên. |
| **Chuyển động** | `150–250ms`; tôn trọng cài đặt hệ thống **Remove animations** (chuyển sang crossfade hoặc cắt thẳng). | Push/Sheet chuyển động chuẩn; tôn trọng **Reduce Motion** (crossfade thay parallax/slide). |

---

## 5. Chuẩn Accessibility, Font Scaling & 4 Trạng thái Bắt buộc

1. **Tương phản WCAG AA (Bắt buộc trước Gate 3):**
   - Vá `SubTextColor` Light trong `Colors.axaml` từ `#ababab` sang `#5C6470` (>= 5.5:1 trên nền trắng và `#F5F5F9`), giữ Dark mode `#A9AEB8` (>= 7:1).
   - Chữ trong ô học phần TKB (`TimetableView`) giữ mực tối `#051c3b` / `#343A40` trên nền pastel sáng ở cả Light lẫn Dark.
2. **Trình đọc màn hình (TalkBack & VoiceOver):**
   - Mọi nút chỉ có icon (Back, Đóng, Chia sẻ, Sửa, Xóa, Tài khoản, Hiện/ẩn mật khẩu, Toggle preset) **bắt buộc** khai báo `AutomationProperties.Name` bằng tiếng Việt rõ nghĩa.
3. **Co giãn cỡ chữ (`font_scale 1.3x` & Dynamic Type):**
   - Bật `TextWrapping="Wrap"` cho tên học phần, tên giảng viên, thông báo học phí và nhãn dài.
   - Không đặt `Height` cứng trên card hoặc `ListBoxItem` chứa văn bản nhiều dòng để tránh cắt chữ khi phóng to chữ ở mức `1.3x` (Android) hoặc Large Dynamic Type (iOS).
4. **4 Trạng thái đầy đủ (Operate Mode):**
   - **Loading:** Dùng `Skeleton` (`Ursa`) hoặc chỉ báo tiến trình gọn inline trong nút (`SignInCommand.IsExecuting`), không đặt spinner trống giữa trang.
   - **Empty:** Giải thích rõ bối cảnh bằng tiếng Việt + tối đa 1 nút hành động chính (ví dụ tạo phương án TKB đầu tiên).
   - **Error:** Thông báo nguyên nhân dễ hiểu (kèm lưu ý khi MyCTU quá tải/bảo trì) + nút **Thử lại** rõ ràng.
   - **Interactive:** Đủ các trạng thái `pressed`, `focused`, `disabled`, `selected` trên mọi control; không tạo affordance chỉ xuất hiện khi hover chuột.
