using Microsoft.EntityFrameworkCore;

namespace VenueBookings.Integration.Tests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MigrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Migrations_bring_an_empty_database_up_to_date()
    {
        await using var context = postgres.CreateDbContext();
        var cancellationToken = TestContext.Current.CancellationToken;

        await context.Database.MigrateAsync(cancellationToken);

        Assert.Empty(await context.Database.GetPendingMigrationsAsync(cancellationToken));
        Assert.Equal(context.Database.GetMigrations(), await context.Database.GetAppliedMigrationsAsync(cancellationToken));
    }
}
