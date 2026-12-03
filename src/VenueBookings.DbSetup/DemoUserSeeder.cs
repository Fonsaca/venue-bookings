using VenueBookings.Application.Users;
using VenueBookings.Domain.Users;

namespace VenueBookings.DbSetup;

public sealed class DemoUserSeeder(IUserRepository users, IPasswordHasher passwordHasher)
{
    private const string _demoPassword = "Venue-demo-2026";

    public static IReadOnlyList<DemoUser> DemoUsers { get; } =
    [
        new("Ava Collins", "ava@venue.test", _demoPassword),
        new("Ben Carter", "ben@venue.test", _demoPassword),
    ];

    public async Task<int> SeedAsync(CancellationToken cancellationToken)
    {
        var added = 0;
        foreach (var demoUser in DemoUsers)
        {
            if (await users.ExistsWithEmailAsync(EmailAddress.Parse(demoUser.Email), cancellationToken))
            {
                continue;
            }

            var registration = User.Register(demoUser.Name, demoUser.Email, demoUser.Password, false, passwordHasher);
            if (!registration.IsValid)
            {
                throw new InvalidOperationException($"Demo user {demoUser.Email} breaks the registration rules.");
            }

            await users.AddAsync(registration.Value, cancellationToken);
            added++;
        }

        return added;
    }
}
