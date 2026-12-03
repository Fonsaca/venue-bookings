using VenueBookings.Domain.Users;

namespace VenueBookings.Infrastructure.Database.Users;

public static class UserEntityConverter
{
    public static UserEntity ToEntity(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email.Value,
        PasswordHash = user.PasswordHash,
    };

    public static User ToDomain(UserEntity entity) =>
        User.Restore(entity.Id, entity.Name, EmailAddress.Parse(entity.Email), entity.PasswordHash);
}
