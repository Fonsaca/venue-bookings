extern alias DbSetup;

using DbSetup::VenueBookings.DbSetup;
using Microsoft.EntityFrameworkCore;
using VenueBookings.Domain.Users;
using VenueBookings.Infrastructure.Database.Users;
using VenueBookings.Infrastructure.Security;

namespace VenueBookings.Integration.Tests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DemoUserSeederTests(PostgresFixture postgres)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Seeding_adds_the_demo_coordinators_once_and_they_can_log_in()
    {
        var passwordHasher = new Pbkdf2PasswordHasher();

        await using (var first = await postgres.CreateMigratedDbContextAsync(CancellationToken))
        {
            await new DemoUserSeeder(new UserRepository(first), passwordHasher).SeedAsync(CancellationToken);
        }

        await using var second = postgres.CreateDbContext();
        var addedOnRestart = await new DemoUserSeeder(new UserRepository(second), passwordHasher).SeedAsync(CancellationToken);

        Assert.Equal(0, addedOnRestart);
        foreach (var demoUser in DemoUserSeeder.DemoUsers)
        {
            var email = EmailAddress.Parse(demoUser.Email);
            Assert.Equal(1, await second.Users.CountAsync(user => user.Email == email, CancellationToken));
            var credentials = Credentials.Create(demoUser.Email, demoUser.Password).Value!;
            var stored = await new UserRepository(second).FindByEmailAsync(email, CancellationToken);
            Assert.NotNull(credentials.Authenticate(stored, passwordHasher));
        }
    }
}
