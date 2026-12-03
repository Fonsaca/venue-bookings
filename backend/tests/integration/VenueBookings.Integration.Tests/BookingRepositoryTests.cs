using VenueBookings.Application.Bookings;
using VenueBookings.Application.Rooms;
using VenueBookings.Domain;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;
using VenueBookings.Domain.Users;
using VenueBookings.Infrastructure.Database;
using VenueBookings.Infrastructure.Database.Bookings;
using VenueBookings.Infrastructure.Database.Rooms;
using VenueBookings.Infrastructure.Database.Users;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Users;

namespace VenueBookings.Integration.Tests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class BookingRepositoryTests(PostgresFixture postgres)
{
    private static readonly DateOnly _day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);
    private static readonly TimeZoneInfo _newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_saved_booking_comes_back_whole_with_its_room()
    {
        Booking saved;
        await using (var context = await postgres.CreateMigratedDbContextAsync(_cancellationToken))
        {
            var (room, ava, _) = await ArrangeAsync(context);
            saved = new BookingBuilder().OwnedBy(ava.Id).InRoom(room).On(_day).From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
            new BookingRepository(context).Add(saved);
            await context.SaveChangesAsync(_cancellationToken);
        }

        await using var readContext = postgres.CreateDbContext();
        var loaded = await new BookingRepository(readContext).FindByIdAsync(saved.Id, _cancellationToken);

        Assert.NotNull(loaded);
        Assert.Equal(saved.Room.Name, loaded.Room.Name);
        Assert.Equal(saved.Slot, loaded.Slot);
        Assert.Equal(saved.ClientEmail, loaded.ClientEmail);
        Assert.Equal(BookingStatus.Confirmed, loaded.Status);
        Assert.Equal(saved.CreatedAt, loaded.CreatedAt);
    }

    [Fact]
    public async Task The_list_criteria_are_translated_to_sql_with_the_same_answer_as_the_domain()
    {
        await using var context = await postgres.CreateMigratedDbContextAsync(_cancellationToken);
        var (room, ava, ben) = await ArrangeAsync(context);
        var avasLead = new BookingBuilder().OwnedBy(ava.Id).InRoom(room).On(_day).Build();
        var avasCancelled = new BookingBuilder().OwnedBy(ava.Id).InRoom(room).On(_day).From(15, 16).WithStatus(BookingStatus.Cancelled).Build();
        var avasLater = new BookingBuilder().OwnedBy(ava.Id).InRoom(room).On(_day.AddDays(5)).Build();
        var bensConfirmed = new BookingBuilder().OwnedBy(ben.Id).InRoom(room).On(_day).From(16, 18).WithStatus(BookingStatus.Confirmed).Build();
        var bensLead = new BookingBuilder().OwnedBy(ben.Id).InRoom(room).On(_day).Build();
        var repository = new BookingRepository(context);
        foreach (var booking in new[] { avasLead, avasCancelled, avasLater, bensConfirmed, bensLead })
        {
            repository.Add(booking);
        }

        await context.SaveChangesAsync(_cancellationToken);

        var everything = Criteria(ava.Id, null, room.Id);
        var leadsOnly = Criteria(ava.Id, [BookingStatus.Lead], room.Id);

        Assert.Equal(
            Ids(avasLead, avasCancelled, bensConfirmed),
            Ids([.. await repository.ListAsync(everything, _cancellationToken)]));
        Assert.Equal(Ids(avasLead), Ids([.. await repository.ListAsync(leadsOnly, _cancellationToken)]));
    }

    [Fact]
    public async Task A_second_change_to_the_same_room_waits_for_the_first_and_then_sees_its_hold()
    {
        Guid firstId;
        Guid secondId;
        await using (var setup = await postgres.CreateMigratedDbContextAsync(_cancellationToken))
        {
            var (room, ava, ben) = await ArrangeAsync(setup);
            var first = new BookingBuilder().OwnedBy(ava.Id).InRoom(room).On(_day).From(10, 14).Build();
            var second = new BookingBuilder().OwnedBy(ben.Id).InRoom(room).On(_day).From(12, 16).Build();
            var bookings = new BookingRepository(setup);
            bookings.Add(first);
            bookings.Add(second);
            await setup.SaveChangesAsync(_cancellationToken);
            firstId = first.Id;
            secondId = second.Id;
        }

        await using var firstContext = postgres.CreateDbContext();
        var firstUnitOfWork = new UnitOfWork(firstContext);
        await firstUnitOfWork.BeginAsync(_cancellationToken);
        var firstBookings = new BookingRepository(firstContext);
        var firstBooking = (await firstBookings.FindByIdAsync(firstId, _cancellationToken))!;
        var schedule = await firstBookings.LoadForUpdateAsync(firstBooking.Room, _day, _cancellationToken);

        await using var secondContext = postgres.CreateDbContext();
        var secondPromotion = Service(secondContext).ChangeStatusAsync(
            secondId, new ChangeBookingStatusRequest { Status = BookingStatus.Tentative }, (await OwnerOf(secondContext, secondId)), _cancellationToken);
        await Task.Delay(TimeSpan.FromMilliseconds(500), _cancellationToken);
        Assert.False(secondPromotion.IsCompleted);

        Assert.Null(schedule.ChangeStatus(firstBooking, BookingStatus.Confirmed, DateTime.Now));
        firstBookings.Update(firstBooking);
        await firstUnitOfWork.CommitAsync(_cancellationToken);

        var result = await secondPromotion;
        Assert.Equal($"{firstBooking.Room.Name} is reserved 10:00 AM–2:00 PM.", result.Conflict?.Message);
    }

    private static async Task<(Room Room, User Ava, User Ben)> ArrangeAsync(VenueBookingsDbContext context)
    {
        var room = new Room(Guid.CreateVersion7(), $"Room {Guid.NewGuid():N}"[..30], 200);
        new RoomRepository(context).Add(room);
        var users = new UserRepository(context);
        var ava = new UserBuilder().WithEmail($"ava-{Guid.NewGuid():N}@venue.test").Build();
        var ben = new UserBuilder().WithEmail($"ben-{Guid.NewGuid():N}@venue.test").Build();
        await users.AddAsync(ava, _cancellationToken);
        await users.AddAsync(ben, _cancellationToken);
        return (room, ava, ben);
    }

    private static async Task<Guid> OwnerOf(VenueBookingsDbContext context, Guid bookingId) =>
        (await new BookingRepository(context).FindByIdAsync(bookingId, _cancellationToken))!.CoordinatorId;

    private static BookingService Service(VenueBookingsDbContext context)
    {
        var bookings = new BookingRepository(context);
        return new BookingService(
            new RoomRepository(context),
            bookings,
            bookings,
            new UnitOfWork(context),
            new VenueClock(TimeProvider.System, _newYork),
            TimeProvider.System);
    }

    private static BookingListCriteria Criteria(Guid viewerId, BookingStatus[]? status, Guid roomId) =>
        BookingListCriteria.For(viewerId, status, roomId, _day, _day, _day).Value!;

    private static Guid[] Ids(params Booking[] bookings) => [.. bookings.Select(booking => booking.Id).Order()];
}
