using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CTUScheduler.Presentation.Services.Navigation;

public sealed class BackNavigationCoordinator : IBackNavigationCoordinator
{
    private readonly Lock _gate = new();
    private readonly List<Registration> _registrations = new();
    private long _nextOrder;

    public IDisposable RegisterHandler(int priority, Func<bool> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        Registration entry;
        lock (_gate)
        {
            entry = new Registration(priority, ++_nextOrder, handler);
            _registrations.Add(entry);
        }

        return new Unsubscriber(this, entry);
    }

    public bool HandleBackRequest()
    {
        Registration[] snapshot;
        lock (_gate)
        {
            if (_registrations.Count == 0)
                return false;

            snapshot = _registrations
                .OrderByDescending(static r => r.Priority)
                .ThenByDescending(static r => r.Order)
                .ToArray();
        }

        foreach (var registration in snapshot)
        {
            if (registration.Handler())
                return true;
        }

        return false;
    }

    private void Unregister(Registration entry)
    {
        lock (_gate)
        {
            _registrations.Remove(entry);
        }
    }

    private sealed record Registration(int Priority, long Order, Func<bool> Handler);

    private sealed class Unsubscriber(BackNavigationCoordinator owner, Registration entry) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                owner.Unregister(entry);
            }
        }
    }
}
