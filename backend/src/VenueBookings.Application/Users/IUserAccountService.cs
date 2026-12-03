using VenueBookings.Domain.Users;

namespace VenueBookings.Application.Users;

public interface IUserAccountService
{
    Task<SessionResult> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken);

    Task<SessionResult> LogInAsync(LogInRequest request, CancellationToken cancellationToken);

    Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);
}
