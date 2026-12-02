using Microsoft.EntityFrameworkCore;

namespace VenueBookings.Infrastructure.Database;

public static class DbContextOptionsBuilderExtensions
{
    public static DbContextOptionsBuilder UseVenueBookingsDatabase(this DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
}
