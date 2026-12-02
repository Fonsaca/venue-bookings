using VenueBookings.Domain.Users;

namespace VenueBookings.Application.Users;

public sealed class UserAccountService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer) : IUserAccountService
{
    public async Task<SessionResult> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        var emailAddress = EmailAddress.TryCreate(request.Email);
        var emailAlreadyRegistered = emailAddress is not null
            && await users.ExistsWithEmailAsync(emailAddress, cancellationToken);

        var registration = User.Register(request.Name, request.Email, request.Password, emailAlreadyRegistered, passwordHasher);
        if (!registration.IsValid)
        {
            return SessionResult.Invalid(registration.Errors);
        }

        await users.AddAsync(registration.Value, cancellationToken);
        return SessionResult.Started(new UserSession(registration.Value, tokenIssuer.Issue(registration.Value)));
    }

    public async Task<SessionResult> LogInAsync(LogInRequest request, CancellationToken cancellationToken)
    {
        var credentials = Credentials.Create(request.Email, request.Password);
        if (!credentials.IsValid)
        {
            return SessionResult.Invalid(credentials.Errors);
        }

        var userWithThisEmail = credentials.Value.Email is null
            ? null
            : await users.FindByEmailAsync(credentials.Value.Email, cancellationToken);

        var user = credentials.Value.Authenticate(userWithThisEmail, passwordHasher);
        return user is null
            ? SessionResult.Rejected()
            : SessionResult.Started(new UserSession(user, tokenIssuer.Issue(user)));
    }

    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        users.FindByIdAsync(userId, cancellationToken);
}
