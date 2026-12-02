using VenueBookings.Domain.Users;

namespace VenueBookings.Identity.Api.Users;

public sealed record UserResponse(Guid Id, string Name, string Email)
{
    public static UserResponse From(User user) => new(user.Id, user.Name, user.Email.Value);
}
