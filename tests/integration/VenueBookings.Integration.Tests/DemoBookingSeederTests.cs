extern alias DbSetup;

using DbSetup::VenueBookings.DbSetup;
using Microsoft.EntityFrameworkCore;
using VenueBookings.Application.Rooms;
using VenueBookings.Domain;
using VenueBookings.Domain.Bookings;
using VenueBookings.Infrastructure.Database;
using VenueBookings.Infrastructure.Database.Bookings;
using VenueBookings.Infrastructure.Database.Rooms;
using VenueBookings.Infrastructure.Database.Users;
using VenueBookings.Infrastructure.Security;

namespace VenueBookings.Integration.Tests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DemoBookingSeederTests(PostgresFixture postgres)
{
    private static readonly VenueClock _clock = new(TimeProvider.System, TimeZoneInfo.FindSystemTimeZoneById("America/New_York"));

    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_fresh_store_gets_rooms_coordinators_and_bookings_in_every_status_once()
    {
        var connectionString = postgres.ConnectionStringForNewDatabase();

        await using (var first = CreateDbContext(connectionString))
        {
            await first.Database.MigrateAsync(_cancellationToken);
            Assert.Equal(3, await SeedAllAsync(first));
        }

        await using var second = CreateDbContext(connectionString);
        Assert.Equal(0, await SeedAllAsync(second));

        var rooms = await second.Rooms.ToListAsync(_cancellationToken);
        var bookings = (await second.Bookings.Include(booking => booking.Room).ToListAsync(_cancellationToken))
            .Select(BookingEntityConverter.ToDomain)
            .ToList();
        var coordinators = await second.Users.ToListAsync(_cancellationToken);

        Assert.Equal(["Boardroom", "Garden Terrace", "Main Hall"], rooms.Select(room => room.Name).Order(StringComparer.Ordinal));
        Assert.Equal(DemoBookingSeeder.DemoBookings.Count, bookings.Count);
        Assert.Equal(Enum.GetValues<BookingStatus>(), bookings.Select(booking => booking.Status).Distinct().Order());
        Assert.All(coordinators, coordinator => Assert.Contains(bookings, booking => booking.CoordinatorId == coordinator.Id));
        Assert.Contains(bookings, booking => bookings.Any(other =>
            other.Room.Id == booking.Room.Id && other.Slot.Date == booking.Slot.Date && other.Slot.Start == booking.Slot.End
            && other.Status.HoldsRoom && booking.Status.HoldsRoom));

        var held = bookings.Where(booking => booking.Status.HoldsRoom).ToList();
        Assert.DoesNotContain(held, booking => held.Any(other =>
            other.Id != booking.Id && other.Room.Id == booking.Room.Id && other.Slot.Overlaps(booking.Slot)));
        Assert.Contains(bookings, booking => booking.Slot.Date < _clock.Today());
        Assert.Contains(bookings, booking => booking.Slot.Date > _clock.Today());
    }

    private static VenueBookingsDbContext CreateDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<VenueBookingsDbContext>();
        options.UseVenueBookingsDatabase(connectionString);
        return new VenueBookingsDbContext(options.Options);
    }

    private static async Task<int> SeedAllAsync(VenueBookingsDbContext context)
    {
        var unitOfWork = new UnitOfWork(context);
        var rooms = new RoomRepository(context);
        var users = new UserRepository(context);
        var roomsAdded = await new RoomSeeder(rooms, unitOfWork).SeedAsync(_cancellationToken);
        await new DemoUserSeeder(users, new Pbkdf2PasswordHasher()).SeedAsync(_cancellationToken);
        var bookingsAdded = await new DemoBookingSeeder(users, rooms, new BookingRepository(context), unitOfWork, _clock, TimeProvider.System)
            .SeedAsync(_cancellationToken);
        Assert.Equal(roomsAdded == 0 ? 0 : DemoBookingSeeder.DemoBookings.Count, bookingsAdded);
        return roomsAdded;
    }
}
