using System.Collections.Generic;
using CTUScheduler.Presentation.Services.Navigation;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Services.Navigation;

public class BackNavigationCoordinatorTests
{
    [Fact]
    public void HandleBackRequest_WhenNoHandlersRegistered_ReturnsFalse()
    {
        var sut = new BackNavigationCoordinator();

        var handled = sut.HandleBackRequest();

        handled.Should().BeFalse();
    }

    [Fact]
    public void HandleBackRequest_InvokesHigherPriorityBeforeLowerPriority_AndStopsOnFirstTrue()
    {
        var sut = new BackNavigationCoordinator();
        var invocationOrder = new List<string>();

        using var low = sut.RegisterHandler(100, () =>
        {
            invocationOrder.Add("low");
            return true;
        });
        using var mid = sut.RegisterHandler(200, () =>
        {
            invocationOrder.Add("mid");
            return false;
        });
        using var high = sut.RegisterHandler(300, () =>
        {
            invocationOrder.Add("high");
            return true;
        });

        var handled = sut.HandleBackRequest();

        handled.Should().BeTrue();
        invocationOrder.Should().Equal(["high"]);
    }

    [Fact]
    public void HandleBackRequest_UsesLifoOrderWithinSamePriority()
    {
        var sut = new BackNavigationCoordinator();
        var invocationOrder = new List<string>();

        using var first = sut.RegisterHandler(300, () =>
        {
            invocationOrder.Add("first");
            return false;
        });
        using var second = sut.RegisterHandler(300, () =>
        {
            invocationOrder.Add("second");
            return true;
        });

        var handled = sut.HandleBackRequest();

        handled.Should().BeTrue();
        invocationOrder.Should().Equal(["second"]);
    }

    [Fact]
    public void HandleBackRequest_DisposedHandlerIsNotInvoked()
    {
        var sut = new BackNavigationCoordinator();
        var highCalled = false;
        var lowCalled = false;

        var high = sut.RegisterHandler(300, () =>
        {
            highCalled = true;
            return true;
        });
        using var low = sut.RegisterHandler(100, () =>
        {
            lowCalled = true;
            return false;
        });

        high.Dispose();
        high.Dispose(); // idempotent

        var handled = sut.HandleBackRequest();

        handled.Should().BeFalse();
        highCalled.Should().BeFalse();
        lowCalled.Should().BeTrue();
    }
}
