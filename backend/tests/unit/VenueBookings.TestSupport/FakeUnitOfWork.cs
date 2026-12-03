using VenueBookings.Application;

namespace VenueBookings.TestSupport;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    private bool _inProgress;

    public int Commits { get; private set; }

    public int Rollbacks { get; private set; }

    public Task BeginAsync(CancellationToken cancellationToken)
    {
        if (_inProgress)
        {
            throw new InvalidOperationException("A unit of work is already in progress.");
        }

        _inProgress = true;
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        if (!_inProgress)
        {
            throw new InvalidOperationException("Begin the unit of work before committing it.");
        }

        _inProgress = false;
        Commits++;
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken cancellationToken)
    {
        if (_inProgress)
        {
            _inProgress = false;
            Rollbacks++;
        }

        return Task.CompletedTask;
    }
}
