using VenueBookings.Domain.Users;

namespace VenueBookings.Application.Users;

public sealed record UserSession(User User, AccessToken Token);
