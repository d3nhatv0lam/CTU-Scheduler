namespace CTUScheduler.AppServices.Abstractions;

/// <summary>
/// Kho lưu một chuỗi bí mật, mã hoá bằng khoá do hệ điều hành quản lý.
/// Head không đăng ký service này thì phiên đăng nhập chỉ nằm trong RAM.
/// </summary>
public interface ISecureStorage
{
    string? Read();
    void Write(string value);
    void Delete();
}
