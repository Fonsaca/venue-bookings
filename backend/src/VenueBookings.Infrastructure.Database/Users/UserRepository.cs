using Microsoft.EntityFrameworkCore;
using VenueBookings.Application.Users;
using VenueBookings.Domain.Users;

namespace VenueBookings.Infrastructure.Database.Users;

public sealed class UserRepository(VenueBookingsDbContext context) : IUserRepository
{
    public Task<bool> ExistsWithEmailAsync(EmailAddress email, CancellationToken cancellationToken) =>
        context.Users.AnyAsync(user => user.Email == email.Value, cancellationToken);

    public async Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken)
    {
        var entity = await context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Email == email.Value, cancellationToken);
        return entity is null ? null : UserEntityConverter.ToDomain(entity);
    }

    public async Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id, cancellationToken);
        return entity is null ? null : UserEntityConverter.ToDomain(entity);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        context.Users.Add(UserEntityConverter.ToEntity(user));
        await context.SaveChangesAsync(cancellationToken);
    }
}
