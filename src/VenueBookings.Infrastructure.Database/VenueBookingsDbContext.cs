using Microsoft.EntityFrameworkCore;
using VenueBookings.Domain.Users;

namespace VenueBookings.Infrastructure.Database;

public sealed class VenueBookingsDbContext(DbContextOptions<VenueBookingsDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VenueBookingsDbContext).Assembly);
}
