namespace VenueBookings.Domain.Users;

public interface ITokenIssuer
{
    AccessToken Issue(User user);
}
