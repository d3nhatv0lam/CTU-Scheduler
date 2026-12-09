using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CTUScheduler.Core.Helpers;

/// <summary>
/// Lightweight LIFO semaphore for prioritizing the most recent work items.
/// </summary>
public class LifoSemaphore
{
    private readonly record struct WaiterEntry(
        TaskCompletionSource<bool> Tcs,
        CancellationTokenRegistration Registration);

    private readonly int _maxConcurrency;
    private int _currentCount;
    private readonly Stack<WaiterEntry> _waiters = new();
    private readonly Lock _lock = new();

    public LifoSemaphore(int maxConcurrency)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxConcurrency);
        _maxConcurrency = maxConcurrency;
    }

    public Task WaitAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        lock (_lock)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromCanceled(cancellationToken);
            }

            if (_currentCount < _maxConcurrency)
            {
                _currentCount++;
                return Task.CompletedTask;
            }

            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            CancellationTokenRegistration registration = default;

            if (cancellationToken.CanBeCanceled)
            {
                registration = cancellationToken.Register(
                    static state =>
                    {
                        var (source, token) = ((TaskCompletionSource<bool>, CancellationToken))state!;
                        source.TrySetCanceled(token);
                    },
                    (tcs, cancellationToken));

                if (tcs.Task.IsCanceled)
                {
                    registration.Unregister();
                    return tcs.Task;
                }
            }

            _waiters.Push(new WaiterEntry(tcs, registration));
            return tcs.Task;
        }
    }

    /// <summary>
    /// Releases a slot and wakes the most recently queued non-canceled waiter.
    /// </summary>
    public void Release()
    {
        lock (_lock)
        {
            while (_waiters.Count > 0)
            {
                var entry = _waiters.Pop();
                entry.Registration.Unregister();

                if (entry.Tcs.TrySetResult(true))
                {
                    return;
                }
            }

            if (_currentCount <= 0)
            {
                throw new SemaphoreFullException("Cannot release LifoSemaphore because no slots are currently held.");
            }

            _currentCount--;
        }
    }
}
