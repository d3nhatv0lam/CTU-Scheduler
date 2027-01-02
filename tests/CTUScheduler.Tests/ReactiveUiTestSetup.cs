using System;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using ReactiveUI.Builder;

namespace CTUScheduler.Tests;

/// <summary>
/// Khởi tạo ReactiveUI một lần trước mọi test. Giống app thật, mọi cập nhật giao diện chạy trên đúng một luồng,
/// nếu không các danh sách đang hiển thị sẽ bị nhiều luồng sửa cùng lúc.
/// </summary>
internal static class ReactiveUiTestSetup
{
    private static Thread? _uiThread;

    private static readonly EventLoopScheduler UiScheduler =
        new(start => _uiThread = new Thread(start) { IsBackground = true, Name = "Test UI" });

    [ModuleInitializer]
    internal static void Initialize() => RxAppBuilder.CreateReactiveUIBuilder()
        .WithMainThreadScheduler(UiScheduler)
        .WithCoreServices()
        .BuildApp();

    /// <summary>Chạy trên luồng giao diện và chờ xong</summary>
    public static T OnUi<T>(Func<T> read) =>
        Thread.CurrentThread == _uiThread ? read() : Observable.Start(read, UiScheduler).Wait();

    /// <inheritdoc cref="OnUi{T}"/>
    public static void OnUi(Action action) => OnUi(() =>
    {
        action();
        return Unit.Default;
    });
}
