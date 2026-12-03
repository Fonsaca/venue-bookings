using VenueBookings.Application.Users;
using VenueBookings.Identity.Api.Users;

namespace VenueBookings.Identity.Api.Sessions;

public sealed record SessionResponse(string Token, DateTimeOffset ExpiresAt, UserResponse User)
{
    public static SessionResponse From(UserSession session) =>
        new(session.Token.Value, session.Token.ExpiresAt, UserResponse.From(session.User));
}
