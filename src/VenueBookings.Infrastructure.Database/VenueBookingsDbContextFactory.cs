using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace VenueBookings.Infrastructure.Database;

public sealed class VenueBookingsDbContextFactory : IDesignTimeDbContextFactory<VenueBookingsDbContext>
{
    private const string DesignTimeConnectionString = "Host=localhost;Database=venue_bookings";

    public VenueBookingsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<VenueBookingsDbContext>();
        options.UseVenueBookingsDatabase(DesignTimeConnectionString);
        return new VenueBookingsDbContext(options.Options);
    }
}
