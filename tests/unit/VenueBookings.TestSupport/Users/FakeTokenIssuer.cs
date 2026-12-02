using VenueBookings.Domain.Users;

namespace VenueBookings.TestSupport.Users;

public sealed class FakeTokenIssuer : ITokenIssuer
{
    public static readonly DateTimeOffset ExpiresAt = new(2026, 12, 2, 13, 0, 0, TimeSpan.Zero);

    public AccessToken Issue(User user) => new($"token-for-{user.Id}", ExpiresAt);
}
