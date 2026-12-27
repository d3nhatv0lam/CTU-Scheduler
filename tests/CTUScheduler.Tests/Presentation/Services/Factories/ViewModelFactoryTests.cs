using System.Runtime.CompilerServices;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Services.Factories;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Services.Factories;

public class ViewModelFactoryTests
{
    [Fact]
    public void Create_WhenDisposableViewModelIsReleased_ContainerDoesNotKeepItAlive()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Dependency>();
        services.AddTransient<DisposableViewModel>();
        using var provider = services.BuildServiceProvider();
        var factory = new ViewModelFactory(provider);

        var references = new[]
        {
            CreateAndDispose(() => factory.Create(typeof(DisposableViewModel))),
            CreateAndDispose(() => factory.Create(typeof(DisposableViewModel), new object()))
        };

        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        references.Should().OnlyContain(reference => !reference.IsAlive);
    }

    // Tách hàm để JIT không giữ biến cục bộ trỏ tới ViewModel
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndDispose(Func<IViewModel> create)
    {
        var viewModel = (DisposableViewModel)create();
        viewModel.Dependency.Should().NotBeNull();
        viewModel.Dispose();
        return new WeakReference(viewModel);
    }

    private sealed class Dependency;

    private sealed class DisposableViewModel(Dependency dependency) : IViewModel, IDisposable
    {
        public Dependency Dependency { get; } = dependency;

        public void Dispose()
        {
        }
    }
}
