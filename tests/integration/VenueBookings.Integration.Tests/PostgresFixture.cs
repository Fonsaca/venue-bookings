using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using VenueBookings.Infrastructure.Database;

namespace VenueBookings.Integration.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public VenueBookingsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<VenueBookingsDbContext>();
        options.UseVenueBookingsDatabase(_container.GetConnectionString());
        return new VenueBookingsDbContext(options.Options);
    }

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
