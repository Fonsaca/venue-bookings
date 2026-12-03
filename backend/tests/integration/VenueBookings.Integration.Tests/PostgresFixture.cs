using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using VenueBookings.Infrastructure.Database;

namespace VenueBookings.Integration.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly SemaphoreSlim _migration = new(1, 1);
    private bool _migrated;

    public string ConnectionString => _container.GetConnectionString();

    public VenueBookingsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<VenueBookingsDbContext>();
        options.UseVenueBookingsDatabase(ConnectionString);
        return new VenueBookingsDbContext(options.Options);
    }

    public async Task<VenueBookingsDbContext> CreateMigratedDbContextAsync(CancellationToken cancellationToken)
    {
        await _migration.WaitAsync(cancellationToken);
        try
        {
            if (!_migrated)
            {
                await using var context = CreateDbContext();
                await context.Database.MigrateAsync(cancellationToken);
                _migrated = true;
            }
        }
        finally
        {
            _migration.Release();
        }

        return CreateDbContext();
    }

    public string ConnectionStringForNewDatabase() =>
        new NpgsqlConnectionStringBuilder(ConnectionString) { Database = $"venue_bookings_{Guid.NewGuid():N}" }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync()
    {
        _migration.Dispose();
        await _container.DisposeAsync();
    }
}
