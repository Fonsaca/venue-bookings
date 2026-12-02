using Microsoft.EntityFrameworkCore;
using VenueBookings.Domain.Users;
using VenueBookings.Infrastructure.Database.Users;
using VenueBookings.Infrastructure.Security;

namespace VenueBookings.Integration.Tests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class UserRepositoryTests(PostgresFixture postgres)
{
    private const string Password = "correct-horse";
    private readonly Pbkdf2PasswordHasher _passwordHasher = new();

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_saved_user_is_found_by_email_and_id_with_only_the_password_hash_stored()
    {
        var user = NewUser(UniqueEmail());
        await using (var context = await postgres.CreateMigratedDbContextAsync(CancellationToken))
        {
            await new UserRepository(context).AddAsync(user, CancellationToken);
        }

        await using var readContext = postgres.CreateDbContext();
        var repository = new UserRepository(readContext);
        var byEmail = await repository.FindByEmailAsync(user.Email, CancellationToken);
        var byId = await repository.FindByIdAsync(user.Id, CancellationToken);

        Assert.NotNull(byEmail);
        Assert.Equal(user.Id, byEmail.Id);
        Assert.Equal(user.Name, byId?.Name);
        Assert.True(await repository.ExistsWithEmailAsync(user.Email, CancellationToken));
        Assert.NotEqual(Password, byEmail.PasswordHash);
        Assert.True(_passwordHasher.Verify(byEmail.PasswordHash, Password));
    }

    [Fact]
    public async Task The_database_refuses_a_second_user_with_the_same_email()
    {
        var email = UniqueEmail();
        await using (var context = await postgres.CreateMigratedDbContextAsync(CancellationToken))
        {
            await new UserRepository(context).AddAsync(NewUser(email), CancellationToken);
        }

        await using var secondContext = postgres.CreateDbContext();

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new UserRepository(secondContext).AddAsync(NewUser(email), CancellationToken));
    }

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@venue.test";

    private User NewUser(string email) => User.Register("Ava Collins", email, Password, false, _passwordHasher).Value!;
}
