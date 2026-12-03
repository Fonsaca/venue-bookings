using VenueBookings.Domain.Users;

namespace VenueBookings.Application.Users;

public interface IUserRepository
{
    Task<bool> ExistsWithEmailAsync(EmailAddress email, CancellationToken cancellationToken);

    Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken);

    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(User user, CancellationToken cancellationToken);
}
