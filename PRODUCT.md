# Product

<!-- impeccable:product-schema 1 -->

## Platform

adaptive

## Users

Sinh viên Đại học Cần Thơ (CTU) trong giai đoạn chuẩn bị đăng ký học phần đầu học kỳ và trong suốt học kỳ khi theo dõi kế hoạch học tập (KHHT), sĩ số lớp học phần, học phí và kết quả học tập.

## Product Purpose

CTU Scheduler giúp sinh viên CTU lập phương án thời khóa biểu không trùng lịch (tự động sinh phương án hoặc tùy chỉnh thủ công), so sánh và quản lý nhiều phương án lịch học, đồng thời tổng hợp thông tin học tập từ hệ thống trường (mốc đăng ký, KHHT, thông báo, học phí, bảng điểm và thống kê kết quả học tập).

Thành công là giúp sinh viên lên phương án lịch học nhanh, chính xác, xuất/chia sẻ thuận tiện (Excel, ảnh, JSON) và nắm bắt tình hình học tập tập trung thay vì tra cứu rời rạc và kẻ lịch thủ công.

## Positioning

Ứng dụng mã nguồn mở hoạt động thuần phía client (Desktop đa nền tảng Windows/macOS/Linux, định hướng mở rộng Android/iOS trên cùng codebase Avalonia), kết nối trực tiếp tới hệ thống MyCTU/HTQL mà không đi qua máy chủ trung gian của nhóm phát triển và không lưu mật khẩu người dùng.

## Operating Context

- Kết nối trực tiếp tới cổng thông tin sinh viên Đại học Cần Thơ (MyCTU / HTQL) và tệp PDF kế hoạch giảng dạy của trường.
- Thường được sử dụng cao điểm vào mùa đăng ký học phần, khi máy chủ trường có thể quá tải, bảo trì, thay đổi cấu trúc HTML/API hoặc bật Captcha.
- Sinh viên dùng ứng dụng để chuẩn bị, lưu nhiều phương án TKB cục bộ (JSON), xuất Excel hoặc ảnh TKB để đối chiếu trước khi tự thao tác đăng ký học phần chính thức trên cổng của trường.

## Capabilities and Constraints

**Tính năng đã xác nhận:**
- Đăng nhập trực tiếp tài khoản sinh viên CTU, hỗ trợ tự động gia hạn phiên trong nền khi đang sử dụng.
- Trang chủ tổng hợp mốc thời gian đăng ký học phần, danh sách KHHT, thông báo từ trường và thông tin học phí.
- Tạo thời khóa biểu nhanh (tự động phối hợp lớp theo môn trong KHHT, tránh trùng lịch, hỗ trợ bộ lọc tránh tiết/buổi) và tùy chỉnh thủ công.
- Cập nhật sĩ số lớp học phần thực tế từ hệ thống trường; quản lý, so sánh nhiều phương án thời khóa biểu.
- Xem bảng điểm và biểu đồ thống kê kết quả học tập.
- Xuất thời khóa biểu ra Excel, sao chép/xuất ảnh TKB và lưu/tải cấu hình cục bộ (JSON).
- Hỗ trợ giao diện Light và Dark mode.

**Ràng buộc bền vững:**
- Chỉ đồng bộ dữ liệu và lập kế hoạch phía client: không tự động gửi lệnh đăng ký học phần thay sinh viên và không cho phép spam cập nhật sĩ số gây quá tải máy chủ MyCTU.
- Không gửi dữ liệu cá nhân/học tập về bất kỳ máy chủ nào của nhóm phát triển; không lưu mật khẩu dưới bất kỳ hình thức nào.
- Phi lợi nhuận, mã nguồn mở theo giấy phép MIT, cung cấp theo nguyên trạng ("AS IS"); lịch học gợi ý luôn cần đối chiếu lại trên hệ thống chính thức của trường.
- Duy trì cả Light và Dark mode.
- Định hướng đa nền tảng thích ứng theo từng hệ điều hành (Desktop hiện tại + Android/iOS).

**Thuật ngữ miền:** KHHT (Kế hoạch học tập), TKB (Thời khóa biểu), MSSV (Mã số sinh viên), HTQL / MyCTU (Hệ thống quản lý học tập của ĐHCT), Nhóm học phần, Tín chỉ (TC).

**Các điểm chủ động để mở (chưa chốt):**
- Nhu cầu hỗ trợ đa ngôn ngữ ngoài tiếng Việt (`vi-VN`).
- Yêu cầu chuẩn accessibility đặc thù ngoài mức dễ đọc và thao tác rõ ràng.

## Brand Commitments

- **Tên sản phẩm:** CTU Scheduler (`CTU-Scheduler`).
- **Tư cách & miễn trừ bắt buộc:** Dự án nghiên cứu khoa học (NCKH) sinh viên Trường Công nghệ Thông tin & Truyền thông — Đại học Cần Thơ; **không phải sản phẩm chính thức của Đại học Cần Thơ** (mọi bề mặt giới thiệu hoặc onboarding phải giữ rõ thông tin này).
- **Ngôn ngữ & giọng điệu:** Tiếng Việt (`vi-VN`), trực tiếp, rõ ràng, thực dụng.
- **Tài sản nhận diện sẵn có:** Logo ứng dụng (`assets/imgs/AppLogo.svg`, `CTUScheduler/Assets/Logo/icon.*`) và logo ĐH Cần Thơ (`CTUScheduler/Assets/Images/CTU Logo/`).

## Evidence on Hand

- Tài liệu & pháp lý: `README.md`, `docs/TERMS_SHORT.md`, `TERMS.md`, `LICENSE` (MIT).
- Minh chứng NCKH: Biên bản duyệt đề tài NCKH cấp trường (`assets/imgs/KetQuaDuyet.jpg`).
- Tư liệu sản phẩm thực tế: Video demo YouTube (liên kết trong `README.md`), ảnh và GIF tính năng thực tế trong `assets/imgs/` và `assets/gifs/`.
- Danh sách 4 thành viên phát triển (sinh viên CTU) trong `README.md` và `CTUScheduler/Core/Models/Settings/AppConstants.cs`.
- **Những gì chưa có (không được tự bịa):** Số liệu lượng người dùng thực tế, testimonial/đánh giá người dùng, bài báo hay xác nhận vận hành chính thức từ ĐHCT ngoài biên bản nghiệm thu NCKH.

## Product Principles

1. **An toàn tài khoản và tôn trọng hạ tầng trường:** Hoạt động thuần client, không lưu mật khẩu, không tự động đăng ký học phần thay sinh viên và tránh gửi yêu cầu quá tải lên MyCTU.
2. **Rõ ràng dưới áp lực mùa đăng ký:** Ưu tiên khả năng quét thông tin nhanh, phát hiện xung đột lịch trực quan và so sánh phương án TKB không gây nhầm lẫn.
3. **Trao quyền kiểm soát cục bộ:** Cho phép thử nghiệm, lưu nhiều phương án và xuất/chia sẻ dữ liệu linh hoạt, trong khi sinh viên giữ quyết định cuối cùng trên cổng chính thức.
4. **Thích ứng đúng nền tảng:** Chia sẻ tối đa lõi nghiệp vụ nhưng tôn trọng thói quen điều hướng, vùng an toàn và thao tác chuẩn của từng hệ điều hành (Desktop, Android, iOS).
5. **Minh bạch nguồn gốc phi lợi nhuận:** Giữ rõ tư cách dự án NCKH sinh viên mã nguồn mở, không gây hiểu nhầm là ứng dụng chính thức của Đại học Cần Thơ.
