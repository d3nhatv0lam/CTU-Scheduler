using System;

namespace CTUScheduler.Presentation.Services.Navigation;

public interface IBackNavigationCoordinator
{
    /// <summary>
    /// Đăng ký handler xử lý nút Back hệ thống. Priority càng cao được gọi càng trước (ví dụ: Overlay = 300, Wizard = 200, Route = 100).
    /// </summary>
    IDisposable RegisterHandler(int priority, Func<bool> handler);

    /// <summary>
    /// Thực thi các handler theo thứ tự ưu tiên giảm dần và LIFO cùng priority. Trả về true nếu sự kiện Back đã được xử lý.
    /// </summary>
    bool HandleBackRequest();
}
