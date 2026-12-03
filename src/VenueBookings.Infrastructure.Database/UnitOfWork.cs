using Microsoft.EntityFrameworkCore.Storage;
using VenueBookings.Application;

namespace VenueBookings.Infrastructure.Database;

public sealed class UnitOfWork(VenueBookingsDbContext context) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;

    public async Task BeginAsync(CancellationToken cancellationToken)
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("A unit of work is already in progress.");
        }

        _transaction = await context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        var transaction = _transaction ?? throw new InvalidOperationException("Begin the unit of work before committing it.");
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await EndAsync(transaction);
    }

    public async Task RollbackAsync(CancellationToken cancellationToken)
    {
        if (_transaction is not { } transaction)
        {
            return;
        }

        await transaction.RollbackAsync(cancellationToken);
        context.ChangeTracker.Clear();
        await EndAsync(transaction);
    }

    private async Task EndAsync(IDbContextTransaction transaction)
    {
        await transaction.DisposeAsync();
        _transaction = null;
    }
}
