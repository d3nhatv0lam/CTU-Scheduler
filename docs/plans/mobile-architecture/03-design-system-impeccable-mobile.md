# Thiết kế Hệ thống Giao diện Mobile theo Chuẩn Impeccable (`CTUScheduler.Mobile.UI`)

**Chế độ bề mặt:** `Operate` (ứng dụng tác vụ học tập, lập kế hoạch & đối chiếu dữ liệu — tham chiếu `.agents/skills/impeccable/reference/operate.md`)  
**Nền tảng:** `adaptive` (Android Material 3 + iOS HIG — tham chiếu `.agents/skills/impeccable/reference/android.md`, `ios.md`, `adapt.native.md`, `craft-floor.md`, `audit.native.md`)  
**Ràng buộc sản phẩm:** Tuân thủ [PRODUCT.md](../../../PRODUCT.md) (Light & Dark mode first-class, tiếng Việt `vi-VN`, hoạt động thuần client, luôn giữ rõ miễn trừ không phải sản phẩm chính thức của ĐHCT).

---

## 1. Bộ công cụ UI đã chốt (Không thêm thư viện bên thứ 3 rủi ro)

Thay vì cài `CherylUI` (đã ngưng phát triển tích cực) hay `Material.Avalonia` (khóa cứng toàn app thành Android trên cả iPhone), `CTUScheduler.Mobile.UI` dùng trực tiếp stack đang ổn định trên Avalonia `12.1.6`:

1. **Avalonia 12 Built-in Controls:**
   - `ItemsRepeater` (`12.0.0`): ảo hóa 60/120Hz cho danh sách thẻ nhóm học phần, KHHT, bảng điểm (thay thế hoàn toàn `DataGrid`).
   - `RefreshContainer`: cử chỉ kéo-để-làm-mới (pull-to-refresh) tự nhiên trên Trang chủ, Quản lý TKB, Bảng điểm.
   - `ScrollViewer`, `SplitView`, `ToggleSwitch`, `TransitioningContentControl`.
2. **`Semi.Avalonia` (`12.1.0.2`) + Phần Overlay của `Irihi.Ursa` (`2.3.1`):**
   - Dùng `Semi.Avalonia` cho token Light/Dark, `Locale.vi-VN.axaml`, form controls sạch (bỏ `Semi.Avalonia.DataGrid`).
   - Dùng `OverlayDialogHost`, `OverlayDrawer` (`Position="Bottom"`), `Skeleton`, `UrsaToast`, `UrsaNotification` để **tái sử dụng 100% `IUserInteractionService`** từ ViewModels.
3. **Icon & Biểu đồ:** `Material.Icons.Avalonia` (`3.0.2`, pure vector `StreamGeometry`, an toàn AOT) và `LiveChartsCore.SkiaSharpView.Avalonia` (`2.2.0`).
4. **4 Control vỏ mỏng tự viết trong `CTUScheduler.Mobile.UI/Controls/`:**
   - `AdaptiveNavigationShell`: Đổi hình thái điều hướng theo Size Class (`Compact` Bottom Bar 4 mục ↔ `Medium` Navigation Rail ↔ `Expanded` SplitView) và đổi skin qua `Theme.Android.axaml` / `Theme.iOS.axaml`.
   - `AdaptiveTopBar`: Android M3 Top App Bar (`64dp` căn trái) vs iOS Large Title thu gọn khi cuộn + inline Back chevron.
   - `AdaptiveSheet` (bọc `Ursa.OverlayDrawer`): `Compact` trượt từ đáy lên (bo góc `28dp` + drag handle Android / bo góc `14pt` + grabber iOS); `Expanded` (Tablet) tự chuyển Modal/Side Drawer không bị bè ngang.
   - `SegmentedBar`: Thanh chọn Thứ 2–CN ở TKB và chuyển Tab Bảng điểm/Biểu đồ (iOS Segmented trượt vs Android Filter Chips/Tabs).

---

## 2. Vì sao UX Flow của `Mobile.UI` được thiết kế khác `Desktop.UI`

| Ngữ cảnh sử dụng | `Desktop.UI` (Chuột/Phím, Màn hình rộng) | `Mobile.UI` (Cảm ứng 1 tay, Màn hình hẹp + Tablet) |
|---|---|---|
| **Tác vụ mở app thường ngày** | Mở xem tổng hợp cả trang chủ 2 cột, lưới TKB 7×9 | Cần quét nhanh trong 10 giây: Kéo làm mới (`RefreshContainer`), chạm mốc Timeline mở Sheet thay hover `ToolTip`, xem TKB theo **Ngày (Day-Agenda)** mặc định trên điện thoại dọc. |
| **Xếp lịch (`FindCourse`)** | Chia đôi màn hình: Trái tìm & `DataGrid`, Phải giỏ môn cố định | Phân tầng 1 tay: Ô tìm kiếm full-width + Section Cards dễ chạm + **Thanh tóm tắt dính đáy** chạm mở **Bottom Sheet giỏ học phần**. |
| **Bộ lọc tránh tiết** | Popup `Width="380"` | **Bottom Sheet** toàn chiều rộng có lưới ô tối thiểu `44–48dp`. |
| **Xuất TKB** | Lưu thẳng `DesktopDirectory` + `explorer.exe` + Copy ảnh `Ctrl+V` | Nút **Chia sẻ ảnh** / **Xuất Excel** gọi Native Share Sheet (gửi Zalo/Drive/Lưu Files). |

---

## 3. Shared Adaptive Primitives (`CTUScheduler/Presentation/Shared/Behaviors/`)

1. **`WindowSizeClassBehavior` (Không check tên thiết bị):**
   - `compact` (`Width < 600`), `medium` (`600 <= Width < 840`), `expanded` (`Width >= 840`), kèm `portrait` / `landscape` và platform tag (`platform-android`, `platform-ios`).
2. **`SafeAreaPaddingBehavior`:**
   - Bám `TopLevel.InsetsManager.SafeAreaPadding` & sự kiện `SafeAreaChanged` để tránh status bar, tai thỏ, Dynamic Island và home indicator.
3. **`KeyboardInsetBehavior`:**
   - Bám `TopLevel.InputPane.StateChanged` & `OccludedRect` để tự đệm đáy cho `ScrollViewer` khi bàn phím mở.
4. **`IBackNavigationCoordinator`:**
   - Thứ tự xử lý Back: Đóng `OverlayDialog`/`AdaptiveSheet` trên cùng → Lùi bước Wizard nếu đang ở bước > 0 → `Router.NavigateBack` → Trả về hệ thống (Android thoát/thu nhỏ; iOS giữ nguyên edge-swipe back).

---

## 4. Đối chiếu Android Material 3 vs iOS HIG

| Tiêu chí | Android (`Theme.Android.axaml` — M3) | iOS (`Theme.iOS.axaml` — HIG) |
|---|---|---|
| **Điều hướng `Compact`** | Material Navigation Bar (`80dp` + bottom inset), pill active bo tròn `16dp`, icon `24dp` + label `12sp` | iOS Tab Bar (`49pt` + bottom inset), viền trên hairline `0.5pt`, icon + label tint `PrimaryBrush` |
| **Điều hướng `Medium` / `Expanded`** | Navigation Rail (`76dp`) / Navigation Drawer (`CompactInline`) | Compact Sidebar / iPad Sidebar (`CompactInline`) |
| **Hành động chính (Create/Add)** | **1 FAB duy nhất** góc dưới-phải trên `TimetableManagerView` | **Nút `+` trên thanh điều hướng trên-phải** (không bê FAB Android sang iOS) |
| **Touch target tối thiểu** | **48 × 48 dp**, khoảng cách `>= 8 dp` | **44 × 44 pt**, có khoảng thở giữa các nút |
| **Bề mặt & Elevation** | Tonal Surface Elevation (`SurfacePrimary` / `SurfaceTonal`), hạn chế drop shadow | Semantic Surfaces + Hairline dividers (`0.5–1pt`), nền nhóm rõ ràng |
| **Phản hồi & Chuyển động** | Snackbar nằm trên Nav Bar; motion `150–250ms`; tôn trọng Remove animations | Toast/Banner dưới Safe Area trên; push/sheet chuẩn; tôn trọng Reduce Motion (crossfade) |

---

## 5. Vá lỗi Tương phản & Chuẩn Accessibility

1. **Vá lỗi tương phản trong [Colors.axaml](../../../CTUScheduler/Presentation/Shared/Styles/Colors.axaml#L28):**
   - `SubTextColor` Light hiện tại (`#ababab` trên `#F5F5F9`) chỉ đạt ~2.2:1 (vi phạm WCAG AA 4.5:1). Đổi sang **`#5C6470`** (>= 5.5:1 trên nền trắng và `#F5F5F9`); giữ Dark mode `#A9AEB8` (>= 7:1).
   - Bổ sung semantic tokens cho Light & Dark: `SurfacePrimaryBrush`, `SurfaceSecondaryBrush`, `SurfaceTonalBrush`, `DividerHairlineBrush`, `PrimaryContainerBrush`, `OnPrimaryContainerBrush`, `DangerSurfaceBrush`.
2. **TalkBack & VoiceOver:**
   - Toàn bộ nút chỉ có icon (Back, Đóng, Chia sẻ, Sửa, Xóa, Tài khoản, Toggle mật khẩu) **bắt buộc** gắn `AutomationProperties.Name="..."` bằng tiếng Việt rõ nghĩa.
   - Cho phép wrap dòng (`TextWrapping="Wrap"`) và tránh khóa `Height` cứng trên card chứa chữ để không cắt chữ khi người dùng bật **font_scale 1.3x** (Android) hoặc **Large Dynamic Type** (iOS).
3. **4 Trạng thái bắt buộc (Operate mode):** Loading (`Skeleton` hoặc progress gọn), Empty (giải thích + 1 nút hành động), Error (thông báo rõ + nút Thử lại), Interactive states (`pressed`/`focused`/`disabled`/`selected`, không phụ thuộc hover/`ToolTip`).
