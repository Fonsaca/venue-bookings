using Microsoft.EntityFrameworkCore;

namespace VenueBookings.Infrastructure.Database;

public sealed class VenueBookingsDbContext(DbContextOptions<VenueBookingsDbContext> options) : DbContext(options);
