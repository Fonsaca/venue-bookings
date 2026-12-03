using Microsoft.EntityFrameworkCore;
using VenueBookings.Infrastructure.Database.Bookings;
using VenueBookings.Infrastructure.Database.Rooms;
using VenueBookings.Infrastructure.Database.Users;

namespace VenueBookings.Infrastructure.Database;

public sealed class VenueBookingsDbContext(DbContextOptions<VenueBookingsDbContext> options) : DbContext(options)
{
    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<RoomEntity> Rooms => Set<RoomEntity>();

    public DbSet<BookingEntity> Bookings => Set<BookingEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VenueBookingsDbContext).Assembly);
}
