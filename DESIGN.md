---
name: CTU Scheduler
description: Hệ thống thiết kế thích ứng cho ứng dụng lập thời khóa biểu và theo dõi học vụ sinh viên Đại học Cần Thơ.
colors:
  ctu-navy: "#1f5ca9"
  ctu-cyan: "#00afef"
  ctu-hover-blue: "#3a7bd5"
  ctu-blue-dark: "#3b82f6"
  ctu-sky-dark: "#38bdf8"
  ctu-gradient-dark-start: "#152a4a"
  ctu-gradient-dark-end: "#1e3a8a"
  canvas-light: "#F5F5F9"
  canvas-dark: "#121212"
  surface-white: "#FFFFFF"
  ink-charcoal: "#343A40"
  ink-snow: "#F9F9F9"
  subtext-slate: "#5C6470"
  subtext-mist: "#A9AEB8"
  hairline-light: "#E3E3E3"
  hairline-dark: "#2D2D2D"
  disabled-ash: "#C2C2C2"
  disabled-iron: "#555555"
  selection-ice: "#F2FBFF"
  selection-abyss: "#0d1f2d"
  danger-crimson: "#D90429"
  danger-coral: "#E63946"
  danger-scarlet: "#F93920"
  danger-rose: "#FCA5A5"
  success-emerald: "#107c41"
  ripple-violet: "#6200EE"
typography:
  display:
    fontFamily: "'K2D', 'Readex Pro', sans-serif"
    fontSize: "45px"
    fontWeight: 700
  headline:
    fontFamily: "'K2D', 'Open Sans', sans-serif"
    fontSize: "26px"
    fontWeight: 700
  title:
    fontFamily: "'K2D', 'Open Sans', sans-serif"
    fontSize: "22px"
    fontWeight: 600
  body:
    fontFamily: "'Open Sans', 'Readex Pro', sans-serif"
    fontSize: "14px"
    fontWeight: 400
  label:
    fontFamily: "'Open Sans', 'Readex Pro', sans-serif"
    fontSize: "12px"
    fontWeight: 600
rounded:
  none: "0px"
  xs: "4px"
  sm: "6px"
  md: "8px"
  card-sm: "10px"
  card-lg: "12px"
  dialog: "20px"
  pill: "50px"
spacing:
  xs: "4px"
  sm: "8px"
  md: "12px"
  lg: "16px"
  xl: "25px"
components:
  button-primary:
    backgroundColor: "{colors.ctu-navy}"
    textColor: "{colors.surface-white}"
    typography: "{typography.label}"
    rounded: "{rounded.sm}"
    padding: "6px 14px"
  button-primary-hover:
    backgroundColor: "{colors.ctu-hover-blue}"
    textColor: "{colors.surface-white}"
  button-ripple:
    backgroundColor: "{colors.ripple-violet}"
    textColor: "{colors.surface-white}"
    rounded: "{rounded.md}"
    height: "45px"
  button-danger:
    backgroundColor: "{colors.surface-white}"
    textColor: "{colors.danger-crimson}"
    typography: "{typography.label}"
    rounded: "{rounded.sm}"
    padding: "6px 14px"
  input-floating:
    backgroundColor: "transparent"
    textColor: "{colors.ink-charcoal}"
    typography: "{typography.body}"
    rounded: "{rounded.none}"
    padding: "8px 0"
    height: "35px"
  card-surface:
    backgroundColor: "{colors.surface-white}"
    textColor: "{colors.ink-charcoal}"
    rounded: "{rounded.card-lg}"
    padding: "25px"
  card-timetable:
    backgroundColor: "{colors.canvas-light}"
    textColor: "{colors.ink-charcoal}"
    rounded: "{rounded.card-sm}"
    padding: "12px"
  nav-item:
    backgroundColor: "transparent"
    textColor: "{colors.ink-charcoal}"
    typography: "{typography.body}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "42px"
  nav-item-selected:
    backgroundColor: "{colors.surface-white}"
    textColor: "{colors.ctu-navy}"
  chip-grade:
    backgroundColor: "{colors.ctu-cyan}"
    textColor: "{colors.surface-white}"
    typography: "{typography.label}"
    rounded: "{rounded.sm}"
    padding: "4px 10px"
---

# Design System: CTU Scheduler

## Overview

**Creative North Star: "Trợ lý Học vụ Chính xác"**

CTU Scheduler được xây dựng cho bối cảnh sử dụng cường độ cao vào mùa đăng ký học phần của sinh viên Đại học Cần Thơ, nơi tốc độ quét thông tin, phát hiện trùng lịch và so sánh phương án thời khóa biểu quyết định trải nghiệm. Hệ thống thị giác đi theo hướng **Operate (tiết chế, rõ cấu trúc, ưu tiên tác vụ)** với nền trung tính sáng/tối tách bạch, sắc xanh học thuật CTU dẫn hướng điểm chạm và dữ liệu học tập được phân khối bằng card và lưới rõ ràng.

Thay vì trang trí nặng nề hay sao chép máy móc giao diện một nền tảng duy nhất, hệ thống giữ chung lõi token màu, kiểu chữ và trạng thái tương tác trong `CTUScheduler/Presentation/Shared/Styles/`, đồng thời cho phép lớp trình bày thích ứng tự nhiên giữa Desktop (`CTUScheduler.Desktop.UI`) và Mobile (`CTUScheduler.Mobile.UI` với Android Material 3 và iOS HIG). Mọi bề mặt giới thiệu hoặc đăng nhập luôn giữ rõ miễn trừ đây là dự án NCKH sinh viên mã nguồn mở, không phải sản phẩm chính thức của Đại học Cần Thơ.

**Key Characteristics:**
- Bảng màu tiết chế lấy xanh dương CTU làm màu nhấn chính trên nền xám lạnh (`Light`) và nền tối chuẩn (`Dark`).
- Hệ chữ đôi gọn nhẹ: `K2D` cho tiêu đề thương hiệu/card và `Open Sans` / `Readex Pro` cho dữ liệu dày đặc.
- Phân tầng thông tin rõ ràng bằng thẻ bo góc vừa phải (`10px–12px`), đường viền mảnh `1px` và bảng màu pastel riêng cho các ô học phần trên thời khóa biểu.
- Hỗ trợ đầy đủ cả Light và Dark mode như hai giao diện ngang hàng, cùng bộ trạng thái tương tác và tải/trống/lỗi nhất quán.

## Colors

Bảng màu sử dụng xanh CTU làm trục nhận diện và giữ phần lớn diện tích ở thang trung tính để bảng điểm, kế hoạch học tập và lưới thời khóa biểu dễ đọc dưới áp lực đăng ký.

### Primary
- **Xanh Học Thuật CTU** (`ctu-navy` ở Light, `ctu-blue-dark` ở Dark): Màu nhấn chủ đạo dùng cho thanh tiêu đề, mục điều hướng đang chọn, nút hành động chính (`btnPrimary`), con trỏ nhập liệu và viền focus (`PrimaryColor` / `PrimaryBrush` trong `Colors.axaml`).
- **Xanh Hover CTU** (`ctu-hover-blue` ở Light, `#4f8cfc` ở Dark): Trạng thái di chuột trên nút chính (`ButtonHoverBrush`), tạo phản hồi sáng hơn nhẹ mà không đổi tông màu.
- **Dải Chuyển Sắc Header** (`CtuGradient`): Chuyển từ `PrimaryColor` sang `SecondaryColor` theo phương ngang ở Light mode, và chuyển sang cặp xanh thẫm (`ctu-gradient-dark-start` → `ctu-gradient-dark-end`) ở Dark mode để tránh chói mắt trên thanh tiêu đề (`header-bar` cao `70px` trong `MainShellView.axaml` và `Controls.axaml`).

### Secondary
- **Xanh Thiên Thanh CTU** (`ctu-cyan` ở Light, `ctu-sky-dark` ở Dark): Màu bổ trợ cho các nút phụ (`btnSecondary`), điểm cuối gradient thương hiệu và điểm nhấn phụ trợ (`SecondaryColor` / `SecondaryBrush`).

### Neutral
- **Nền Căn Bản** (`canvas-light` ở Light, `canvas-dark` ở Dark): Nền vùng nội dung chính phía sau các thẻ (`BaseBackgroundColor`), tách khỏi bề mặt thẻ (`SemiColorBackground1`).
- **Chữ Chính** (`ink-charcoal` ở Light, `ink-snow` ở Dark): Màu chữ tiêu đề mục, tên sinh viên, nhãn điều hướng và dữ liệu chính (`Grey`).
- **Chữ Phụ** (`subtext-slate` mục tiêu cho Light, `subtext-mist` ở Dark): Dùng cho MSSV, thời gian cập nhật, nhãn phụ (`SubTextColor`).
  - *Kế hoạch vá tương phản (Phase 3):* Giá trị hiện hữu trong `Colors.axaml` ở Light mode là `#ababab` trên nền `#F5F5F9` chỉ đạt khoảng ~2.2:1 (vi phạm chuẩn WCAG AA 4.5:1). Kế hoạch chuẩn hóa đổi `SubTextColor` Light sang **`subtext-slate`** (`#5C6470`, đạt >= 5.5:1 trên nền trắng và `#F5F5F9`), giữ nguyên `subtext-mist` (`#A9AEB8`, đạt >= 7:1) ở Dark mode.
- **Viền & Đường Chia** (`hairline-light` ở Light, `hairline-dark` ở Dark): Đường viền thẻ `1px`, đường `Separator` trong sidebar (`BorderColor`).
- **Trạng Thái Vô Hiệu** (`disabled-ash` ở Light, `disabled-iron` ở Dark): Dùng cho nhãn/control bị vô hiệu (`DisableColor`).
- **Nền Cột / Mục Đang Chọn** (`selection-ice` ở Light, `selection-abyss` ở Dark): Highlight nhẹ cho cột hoặc mục được chọn (`SelectedColumnBg`).

### Semantic, Trạng thái & Bảng màu Miền
- **Cảnh báo & Hủy (`RedColor` / `LightRedColor`)**: `danger-crimson` và `danger-coral` (Light), `danger-scarlet` và `danger-rose` (Dark) cho nút đăng xuất, hành động xóa (`btnDanger`), cảnh báo quá hạn lưu (`expired-save`) và hộp thoại phá hủy (`IsDestructive`).
- **Thành công / Xuất Excel (`btnSuccess`)**: `success-emerald` dùng cho nút xuất Excel trên `TimetableManagerView.axaml`.
- **Nút Ripple Mặc định (`Button.ripple`)**: `Controls.Button.axaml` hiện khai báo nền mặc định `ripple-violet` (được dùng trực tiếp tại nút Đăng nhập ở `LoginView.axaml`). Đây là màu kế thừa cần giữ trung thực trong tài liệu hiện trạng và ưu tiên quy chuẩn dần về `PrimaryBrush` trên các màn hình mới.
- **Bảng màu Ô Thời Khóa Biểu (`CourseColorProvider.cs`)**: 11 màu pastel cố định xoay vòng theo mã học phần (`#ffe8ed`, `#d6ecf3`, `#FFFBD9`, `#F1CECD`, `#e2a8c6`, `#eafdeb`, `#daf9f4`, `#c1d5f3`, `#c6eac2`, `#e3f5e0`, `#d1fff4`). Do nền ô luôn sáng, chữ trong ô khóa cố định tương phản tối (`#051c3b` cho tiêu đề chính và `#343A40` cho chi tiết/icon trong `TimetableView.axaml`) ở cả hai theme.
- **Bảng màu Điểm Chữ (`GradeVisualHelper.cs`)**: Map cố định theo xếp loại: `A` (`#2CAFFE`), `B+` (`#544FC5`), `B` (`#00E272`), `C+` (`#FE6A35`), `C` (`#6B8ABC`), `D+` (`#D568FB`), `D` (`#2EE0CA`), `F` (`#FA4B42`), `M` (`#8C8C8C`), `I` (`#FAAD14`), mặc định (`#9CA3AF`).

### Mở rộng Semantic Surface Tokens cho Mobile (Kế hoạch Phase 3)
Khi triển khai `CTUScheduler.Mobile.UI`, bổ sung 7 token ngữ nghĩa vào `ThemeDictionaries` (Light & Dark) trong `Colors.axaml` để tách bạch tầng bề mặt theo Android M3 Tonal Elevation và iOS Semantic Surfaces *(giá trị hex/alpha cụ thể sẽ được khóa trong `Colors.axaml` ở Phase 3, ánh xạ từ hệ màu nền Semi và màu nhấn CTU hiện hữu)*:
- `SurfacePrimary` (`SurfacePrimaryBrush`): Bề mặt card/nội dung nổi chính (ánh xạ từ `SemiColorBackground1`).
- `SurfaceSecondary` (`SurfaceSecondaryBrush`): Bề mặt nhóm phụ hoặc thanh đáy/sidebar (ánh xạ từ `BaseBackgroundColor` / `SemiColorBackground2`).
- `SurfaceTonal` (`SurfaceTonalBrush`): Bề mặt nhấn tonal nhẹ cho chip đang chọn, thẻ tóm tắt hoặc M3 tonal card.
- `DividerHairline` (`DividerHairlineBrush`): Đường chia mảnh `0.5pt–1px` theo chuẩn iOS HIG & M3 (kế thừa vai trò `BorderColor`).
- `PrimaryContainer` (`PrimaryContainerBrush`) & `OnPrimaryContainer` (`OnPrimaryContainerBrush`): Nền pill active của Android Navigation Bar, chip lọc đang chọn và chữ/icon tương phản trên nền đó.
- `DangerSurface` (`DangerSurfaceBrush`): Nền nhẹ cho banner cảnh báo hoặc trạng thái hủy/xung đột lịch.

### Named Rules
**The Restrained Accent Rule.** Màu nhấn `PrimaryBrush` chỉ dành cho hành động chính, mục điều hướng đang chọn, con trỏ và viền focus; không phủ màu bão hòa lên toàn bộ bề mặt thẻ hay các trạng thái tĩnh.
**The Contrast Floor Rule.** Mọi văn bản phụ và nhãn biểu mẫu phải đạt tối thiểu 4.5:1 trên bề mặt nền chứa nó; chữ đặt trên ô học phần pastel của TKB luôn dùng mực tối cố định (`#051c3b` / `#343A40`) bất kể Light hay Dark mode.

## Typography

**Display Font:** `K2D` Bold (`avares://CTUScheduler/Assets/Fonts/K2D-Bold.ttf#K2D`)
**Body Font:** `Open Sans` Regular (`avares://CTUScheduler/Assets/Fonts/OpenSans-Regular.ttf#Open Sans`) cùng `Readex Pro` Regular (`avares://CTUScheduler/Assets/Fonts/ReadexPro-Regular.ttf#Readex Pro`)
**Label/Mono Font:** `Open Sans` Regular (trọng số Medium/SemiBold cho nhãn ngắn, số liệu KPI và bảng)

**Character:** Bộ chữ ưu tiên tính thực dụng và hỗ trợ đầy đủ dấu tiếng Việt. `K2D` tạo nét hình học rõ cho tiêu đề ứng dụng và đầu mục card, trong khi `Open Sans` và `Readex Pro` giữ độ thoáng khi hiển thị mã học phần, số tín chỉ và bảng điểm dày đặc. Trên Mobile (`Theme.Android.axaml` / `Theme.iOS.axaml`), kiểu chữ ánh xạ sang thang hệ thống (`sp` với Roboto fallback trên Android, Dynamic Type trên iOS) để tôn trọng cỡ chữ người dùng cài đặt.

### Hierarchy
- **Display** (`700`, `45px` / `40px` trên màn hình Đăng nhập): Chỉ dùng cho tên ứng dụng `CTU Scheduler` và tiêu đề màn hình `Đăng nhập` trong `LoginView.axaml`.
- **Headline** (`700`, `26px`, hoặc `24px` `600` ở `TimetableManagerView`): Tiêu đề trang trên thanh `header-bar` (`MainShellView.axaml`) và tiêu đề cấp trang.
- **Title** (`600`, `22px` ở `HomeView` CardTitle, `15px–16px` `700/600` cho tên sinh viên & mục con): Đầu mục thẻ chức năng và nhóm nội dung.
- **Body** (`400`, `14px` mặc định, `16px` cho `TextBox.input.floating`): Văn bản mô tả, mục điều hướng, nội dung danh sách học phần.
- **Label** (`600` hoặc `500`, `12px–13px`): Nhãn nút bấm (`btnPrimary`, `btnDanger`), badge trạng thái, nhãn cột bảng, phiên bản ứng dụng (`TxtAppVersion`).

### Named Rules
**The Wrap-Before-Clip Rule.** Mọi tiêu đề môn học, tên giảng viên và nội dung thẻ trên Mobile phải bật xuống dòng (`TextWrapping="Wrap"`) thay vì khóa `Height` cứng, đảm bảo không cắt chữ ở `font_scale 1.3x` (Android) hoặc Large Dynamic Type (iOS).
**The System-Scale Compliance Rule.** Không dùng một font hiển thị (`K2D`) cho nhãn nút, ô nhập liệu hay dữ liệu bảng dày; mọi cỡ chữ Mobile phải scale theo cài đặt hệ thống thay vì pixel cứng.

## Layout

Giao diện Desktop tổ chức quanh bộ khung `SplitView` (`MainShellView.axaml`): thanh bên trái có chiều rộng mở `250px` (`OpenPaneLength="250"`), thu gọn `68px` (`CompactPaneLength="68"`), tự chuyển `CompactInline` sang `CompactOverlay` khi bề rộng nhỏ hơn `850px`. Vùng nội dung chính gồm `header-bar` cao `70px` phía trên và vùng cuộn có đệm `16px` bao quanh `RoutedViewHost`. Các trang giàu dữ liệu như `HomeView.axaml` dùng lưới phản hồi từ 1 cột sang 2 cột (`.main-grid.large`), mỗi card có padding `25px`.

Trên Mobile (`CTUScheduler.Mobile.UI`), cấu trúc không gian tách theo 3 **Window Size Classes** thông qua `WindowSizeClassBehavior` (không kiểm tra tên thiết bị):
- **Compact (`< 600`):** Bố cục 1 cột tối ưu thao tác 1 tay, thanh điều hướng đáy 4 mục (`Học phần`, `Trang chủ`, `Kết quả học tập`, `Liên hệ`), tìm kiếm/lọc đặt sát tầm với, và các tác vụ phụ mở qua `AdaptiveSheet` từ đáy.
- **Medium (`600–839`):** Navigation Rail `76dp` bên trái, nội dung mở rộng lên 2 cột cho danh sách TKB và KPI.
- **Expanded (`>= 840`):** `SplitView` (`CompactInline`), cho phép khôi phục bố cục 2 cột tìm kiếm + giỏ môn ở `FindCourseView` và lưới TKB 7 cột đầy đủ.

Nhịp khoảng cách bám thang thực tế của repo (`4px`, `8px`, `12px`, `16px`, `25px`) kết hợp đệm động từ `SafeAreaPaddingBehavior` (status bar, Dynamic Island, home indicator) và `KeyboardInsetBehavior` (đệm đáy khi bàn phím ảo mở).

## Elevation & Depth

Hệ thống hiện tại trên Desktop sử dụng mô hình **bóng đổ nhẹ kết hợp viền mảnh `1px`**: các thẻ nội dung (`HomeView` Card, `MainCard`, `TimetableCard`) dùng độ mờ alpha thấp (`#08000000` đến `#1A000000`) và tăng nhẹ khi hover, trong khi các lớp phủ nổi (`dialog-boxshadow` trong `Controls.axaml`) và nút `Button.ripple` dùng `ShadowAssist` (`ShadowDepth.Depth0` đến `Depth5` và `CenterDepth1`–`CenterDepth5` với `Color.FromArgb(76, 0, 0, 0)`).

Khi thích ứng sang Mobile, độ sâu chuyển sang phân tầng theo chuẩn gốc từng hệ điều hành: **Tonal Surface Elevation** trên Android Material 3 (`SurfacePrimary` / `SurfaceTonal`, hạn chế drop shadow đại trà) và **Semantic Surfaces + Hairline Dividers (`0.5–1pt`)** trên iOS HIG.

### Shadow Vocabulary
- **Subtle Card Ambient (`HomeView` Card)** (`BoxShadow: 0 4 15 0 #0D000000`): Độ nổi tĩnh rất nhẹ cho các khối thông tin lớn trên trang chủ.
- **Main Container (`TimetableManager` MainCard)** (`BoxShadow: 0 4 16 0 #08000000`): Độ nổi nền cho khung quản lý danh sách phương án TKB.
- **Interactive Card Rest / Hover (`TimetableCard`)** (`BoxShadow: 0 2 8 0 #0A000000` → `:pointerover` `0 4 16 0 #1A000000` + `scale(1.02)`): Phản hồi nhấc nhẹ khi di chuột trên Desktop.
- **Dialog Overlay (`dialog-boxshadow` trong `Controls.axaml`)** (`BoxShadow: 0 0 1 #4a000000, 0 4 14 #1a000000`): Viền bóng và đổ bóng cho hộp thoại nổi.
- **ShadowAssist Presets (`ShadowAssist.cs`)**: `Depth1` (`Blur=5, Offset=(1,1)`), `Depth3` (`Blur=14, Offset=(4.5,4.5)`), `CenterDepth3` (`Blur=14, Offset=(0,4.5)`), dùng cho `Border.ShadowCard` (`BoxShadow.axaml`) và `Button.ripple` (`Controls.Button.axaml`).

### Named Rules
**The Flat-By-Default Mobile Rule.** Trên `CTUScheduler.Mobile.UI`, thẻ danh sách giữ phẳng bằng nền phân lớp tonal và viền hairline `0.5–1px`; chỉ dành bóng đổ rõ rệt cho lớp nổi thực sự như FAB Android và Bottom Sheet/Modal.

## Shapes

Ngôn ngữ hình khối dùng bo góc mềm vừa phải để tạo cảm giác thân thiện nhưng vẫn gọn gàng khi xếp nhiều thẻ dữ liệu cạnh nhau:
- **Trường nhập liệu (`0px`):** `TextBox.input.floating` dùng nền trong suốt và chỉ gạch chân `1px` bên dưới (`CornerRadius="0"`).
- **Thành phần vi mô & ô lịch (`4px–6px`):** Nút thao tác trong `TimetableManagerView` (`btnPrimary`, `btnSecondary`, `btnDanger`, `btnSuccess`, `btnTopAction`), ô tiết học trên `TimetableView` (`6px`), và badge trạng thái học phí/điểm chữ (`6px`).
- **Mục điều hướng & nút CTA (`8px`):** Mục trong `lBoxNavigation`, `BtnLogout`, `ExpandToggleButton` (`MainShellView.axaml`) và nút Đăng nhập (`LoginView.axaml`).
- **Thẻ dữ liệu (`10px–12px`):** `CornerBorder` (`Controls.axaml`) và `TimetableCard` dùng `10px`; các card lớn như `HomeView` Card, `MainCard`, `GradesView` dùng `12px`.
- **Hộp thoại & khối đặc biệt (`20px`, `40px`, `50px`):** `CrashReportWindow` / `UpdateView` / `ContributorCard` dùng `20px`; khung phải `LoginView` bo góc trái `40 0 0 40`; nhãn tròn hoặc trạng thái dạng viên dùng `50px`.
- **Bottom Sheet Mobile:** `AdaptiveSheet` giữ hình thái gốc theo từng OS (`28dp` hai góc trên + drag handle trên Android M3; `14pt` + grabber trên iOS HIG).

## Components

### Buttons
Nút thao tác rõ phân cấp, chuyển màu nền/viền trong `200ms` (hoặc thu opacity xuống `0.7–0.8` khi nhấn), tuyệt đối không lạm dụng trang trí.
- **Shape:** Bo góc `6px` cho nhóm nút chức năng (`btnPrimary`, `btnSecondary`, `btnDanger`, `btnSuccess`, `btnTopAction`); `8px` cho nút CTA lớn trên màn hình đăng nhập.
- **Primary (`btnPrimary`):** Nền `PrimaryBrush` (`ctu-navy`), chữ trắng (`12px`, `SemiBold`), padding `6px 14px`. Trạng thái hover chuyển sang `ButtonHoverBrush` (`ctu-hover-blue`).
- **Hover / Focus:** `BrushTransition` `200ms` cho Background/Foreground/BorderBrush; `Button.ripple` dùng lớp phủ trắng `Opacity=0.12` kèm `RippleEffect` (`Opacity=0.3`) và nâng bóng `Depth1` → `CenterDepth3` (`100ms` `QuadraticEaseOut`).
- **Secondary / Danger / Success:** Dạng viền mảnh `1px` nền `SemiColorBackground1`, chữ và viền đồng màu (`SecondaryBrush`, `RedColor`, `#107c41`), khi hover lấp đầy nền màu tương ứng và đảo chữ sang trắng.
- **Mobile Primary Create:** 1 FAB duy nhất góc dưới-phải trên `TimetableManagerView` cho Android; chuyển thành nút `+` trên thanh điều hướng trên-phải cho iOS. Mọi nút chạm tối thiểu `48×48dp` (Android) / `44×44pt` (iOS).

### Chips / Badges
Dùng để truyền đạt trạng thái học phí, đợt đăng ký và điểm chữ mà không làm rối khối chữ chính.
- **Style:** Nhãn `12px` `SemiBold`, bo góc `6px`, nền đặc theo bảng màu ngữ nghĩa (`GradeLetterToBrushConverter` cho điểm chữ `A`..`F`) hoặc nền nhạt/viền rõ cho trạng thái đủ học phí / nợ học phí (`HomeView.axaml`).
- **State:** Trên Mobile, `SegmentedBar` đảm nhiệm chuyển thứ T2–CN (ở `TimetableView`) và chuyển tab Bảng điểm/Biểu đồ (ở `GradesView`), thể hiện dưới dạng Filter Chips/Tabs (Android) hoặc Segmented Control trượt (iOS).

### Cards / Containers
Khối chứa dữ liệu có thể quét nhanh theo chiều dọc hoặc lưới 2 cột.
- **Corner Style:** `10px` (`CornerBorder`, `TimetableCard`) hoặc `12px` (`HomeView` Card, `MainCard`).
- **Background:** `SemiColorBackground1` (hoặc `SurfacePrimaryBrush` trên Mobile) đặt trên nền `BaseBackgroundColor` (`canvas-light` / `canvas-dark`); `TimetableCard` dùng `SemiColorBackground2`.
- **Shadow Strategy:** Bóng mờ nhẹ trên Desktop (`0 4 15 0 #0D000000` cho Card, `0 2 8 0 #0A000000` cho `TimetableCard`), chuyển sang phân tầng tonal hoặc hairline trên Mobile.
- **Border:** `1px` `BorderColor` trên `CornerBorder`, `MainCard` và `TimetableCard`.
- **Internal Padding:** `25px` cho `HomeView` Card; `12px` cho `TimetableCard`. Trên Mobile dùng `ItemsRepeater` ảo hóa thay cho `DataGrid` và bỏ kích thước cứng (`Width="260" Height="248"`).

### Inputs / Fields
Ô nhập liệu tối giản theo kiểu Material underline (`Controls.Textbox.axaml`), tiết kiệm chiều cao dọc.
- **Style:** Nền trong suốt, viền dưới `1px` `SemiGrey5`, `CornerRadius="0"`, `MinHeight="35"`, padding `0 8`, cỡ chữ `16px`, `CaretBrush` và `SelectionBrush` là `PrimaryBrush`. Biến thể `.reveal` bổ sung nút bật/tắt ẩn mật khẩu với icon `Eye` / `EyeOff` (cần mở rộng vùng chạm lên `>= 44–48dp` trên Mobile).
- **Focus:** Nhãn `PART_FloatingWatermark` (`14px` `SemiBold`, màu `PrimaryBrush`) trượt lên với `Opacity` và `Margin` transition `200ms`; thanh gạch chân `PART_AnimatedUnderline` (`1px`, `PrimaryBrush`) bung `scaleX(0 → 1)` trong `250ms` `CubicEaseOut`.
- **Error / Disabled:** Bọc trong `DataValidationErrors` chuẩn Avalonia; văn bản bị vô hiệu hạ về `DisableColor`.

### Navigation
- **Desktop (`MainShellView.axaml`):** `SplitView` nền `SemiColorBackground1` có viền phải `1px` `BorderColor`, đầu sidebar gắn logo CTU trên nền `CtuGradientStartBrush` và thẻ `StudentInfoCard` (`MinHeight="90"`, bo góc đáy `0,0,15,15`). Mỗi `ListBoxItem` cao `42px`, bo góc `8px`, có `RippleEffect`; trạng thái `:selected` đánh dấu vạch trái `PrimaryBrush` (padding `4px`) và nền `SemiColorBackground1` cùng icon/chữ `PrimaryBrush`.
- **Mobile (`AdaptiveNavigationShell` + `AdaptiveTopBar`):** Thứ tự 4 tab đặt **`Học phần` (`TimetableManagerViewModel`) làm tab mở đầu ngay sau đăng nhập**, tiếp theo là `Trang chủ`, `Kết quả học tập`, `Liên hệ`. Ở `Compact`, Android dùng Navigation Bar `80dp` với pill active `16dp`; iOS dùng Tab Bar `49pt` viền trên hairline `0.5pt` tint `PrimaryBrush`. Avatar trên `AdaptiveTopBar` mở Account `AdaptiveSheet` chứa thông tin sinh viên, chuyển giao diện Light/Dark, GitHub và Đăng xuất.

### Signature Component: Timetable Grid & Course Cells
Ô học phần trên `TimetableView.axaml` là thành phần đặc trưng nhất của ứng dụng:
- Bo góc `6px`, viền `1px`, `ClipToBounds="True"`, nền lấy xoay vòng từ 11 màu pastel của `CourseColorProvider.cs`, chữ khóa màu tối `#051c3b` / `#343A40` để bảo toàn độ đọc ở cả hai theme.
- Lớp `.cancelled` giảm opacity thẻ xuống `0.6` và hiện `.cancelled-overlay` (khôi phục/mờ overlay khi tương tác trong `200–250ms` `SineEaseInOut`).
- Lớp `.preview` ẩn `.detail` để `TimetablePreviewRenderer` xuất thumbnail gọn cho `TimetableManagerView` và `TimetableSchedulerView`.
- Trên Mobile `Compact + Portrait`, mặc định hiển thị dạng **Day-Agenda** theo từng thứ (chọn qua `SegmentedBar` T2–CN) kèm nút chuyển sang **lưới 7 cột cuộn ngang**.

## Do's and Don'ts

### Do:
- **Do** giữ nguyên hệ token trong `Colors.axaml` và `Fonts.axaml` dưới URI `avares://CTUScheduler/...`, đồng thời vá `SubTextColor` Light từ `#ababab` lên `#5C6470` (>= 4.5:1) trước khi xuất bản giao diện Mobile.
- **Do** giữ rõ miễn trừ dự án NCKH sinh viên (*"không phải sản phẩm chính thức của ĐHCT"*) trên màn hình Đăng nhập và Liên hệ theo `PRODUCT.md`.
- **Do** thiết kế đầy đủ 4 trạng thái (Loading bằng `Skeleton`, Empty có giải thích + 1 CTA, Error có nút Thử lại, và Interactive `pressed`/`focused`/`disabled`/`selected`) trên mọi màn hình dữ liệu.
- **Do** dùng `ItemsRepeater` dạng thẻ + `RefreshContainer` + `AdaptiveSheet` trên Mobile, đảm bảo mọi vùng chạm tối thiểu `48×48dp` (Android) / `44×44pt` (iOS) và mọi nút chỉ có icon đều gắn `AutomationProperties.Name` tiếng Việt.
- **Do** giữ nguyên chế độ `.preview` của `TimetableView` để không làm gãy luồng render ảnh thumbnail của `TimetablePreviewRenderer`.

### Don't:
- **Don't** đưa `DataGrid`, kích thước thẻ cứng (`Width="260" Height="248"`), hay tương tác chỉ phụ thuộc hover/`ToolTip` lên màn hình cảm ứng Mobile.
- **Don't** mang FAB góc dưới-phải của Android sang iOS (iOS dùng nút `+` trên Top Bar) hoặc chặn cử chỉ edge-swipe back của iOS và nút Back hệ thống của Android.
- **Don't** dùng màu chữ sáng cho nội dung bên trong ô học phần TKB ở Dark mode khi nền ô vẫn lấy từ bảng màu pastel sáng của `CourseColorProvider`.
- **Don't** khóa `Height` cứng cho thẻ hoặc nhãn chứa văn bản có thể bị cắt khi bật `font_scale 1.3x` (Android) hoặc Large Dynamic Type (iOS).
- **Don't** lạm dụng `Button.ripple` màu `#6200EE` cho các thành phần mới khi đã có `PrimaryBrush` (`#1f5ca9` / `#3b82f6`).
