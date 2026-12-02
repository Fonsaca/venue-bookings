using VenueBookings.Domain.Users;

namespace VenueBookings.DbSetup;

public sealed class DemoUserSeeder(IUserRepository users, IPasswordHasher passwordHasher)
{
    private const string DemoPassword = "Venue-demo-2026";

    public static readonly IReadOnlyList<DemoUser> DemoUsers =
    [
        new("Ava Collins", "ava@venue.test", DemoPassword),
        new("Ben Carter", "ben@venue.test", DemoPassword),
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
