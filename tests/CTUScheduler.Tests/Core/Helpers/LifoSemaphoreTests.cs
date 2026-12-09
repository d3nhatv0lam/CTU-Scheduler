using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Helpers;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Core.Helpers;

public class LifoSemaphoreTests
{
    [Fact]
    public void Constructor_NonPositiveMaxConcurrency_ThrowsArgumentOutOfRangeException()
    {
        Action actZero = () => _ = new LifoSemaphore(0);
        Action actNegative = () => _ = new LifoSemaphore(-1);

        actZero.Should().Throw<ArgumentOutOfRangeException>();
        actNegative.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task WaitAsync_PreCanceledTokenWhenSlotAvailable_ReturnsCanceledWithoutConsumingSlot()
    {
        var semaphore = new LifoSemaphore(1);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var waitTask = semaphore.WaitAsync(cts.Token);

        waitTask.IsCanceled.Should().BeTrue();
        await semaphore.WaitAsync();
        semaphore.Release();
    }

    [Fact]
    public async Task Release_WhenMultipleWaitersQueued_WakesInLifoOrder()
    {
        var semaphore = new LifoSemaphore(1);
        await semaphore.WaitAsync();

        var waiter1 = semaphore.WaitAsync();
        var waiter2 = semaphore.WaitAsync();
        var waiter3 = semaphore.WaitAsync();

        var completionOrder = new List<int>();
        var t1 = waiter1.ContinueWith(_ => completionOrder.Add(1), TaskContinuationOptions.ExecuteSynchronously);
        var t2 = waiter2.ContinueWith(_ => completionOrder.Add(2), TaskContinuationOptions.ExecuteSynchronously);
        var t3 = waiter3.ContinueWith(_ => completionOrder.Add(3), TaskContinuationOptions.ExecuteSynchronously);

        semaphore.Release();
        await t3;
        semaphore.Release();
        await t2;
        semaphore.Release();
        await t1;
        semaphore.Release();

        completionOrder.Should().Equal(3, 2, 1);
    }

    [Fact]
    public async Task Release_WhenTopWaiterCanceled_SkipsCanceledAndWakesNextWaiter()
    {
        var semaphore = new LifoSemaphore(1);
        await semaphore.WaitAsync();

        using var cts = new CancellationTokenSource();
        var waiter1 = semaphore.WaitAsync();
        var waiter2 = semaphore.WaitAsync(cts.Token);

        cts.Cancel();
        await Assert.ThrowsAsync<TaskCanceledException>(() => waiter2);

        semaphore.Release();
        await waiter1;
        semaphore.Release();

        waiter1.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public void Release_WhenNoSlotHeld_ThrowsSemaphoreFullException()
    {
        var semaphore = new LifoSemaphore(1);

        Action act = () => semaphore.Release();

        act.Should().Throw<SemaphoreFullException>();
    }

    [Fact]
    public async Task Release_AfterNormalWaiterCompletes_UnregistersFromLongLivedToken()
    {
        var semaphore = new LifoSemaphore(1);
        using var longLivedCts = new CancellationTokenSource();
        await semaphore.WaitAsync(longLivedCts.Token);

        var queuedWaiter = semaphore.WaitAsync(longLivedCts.Token);
        semaphore.Release();
        await queuedWaiter;

        longLivedCts.Cancel();
        queuedWaiter.IsCompletedSuccessfully.Should().BeTrue();
        semaphore.Release();
    }
}
