using VenueBookings.Application;
using VenueBookings.Application.Bookings;
using VenueBookings.Application.Rooms;
using VenueBookings.Application.Users;
using VenueBookings.Domain;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Users;

namespace VenueBookings.DbSetup;

public sealed class DemoBookingSeeder(
    IUserRepository users,
    IRoomRepository rooms,
    IBookingRepository bookings,
    IUnitOfWork unitOfWork,
    VenueClock clock,
    TimeProvider timeProvider)
{
    private static readonly string _ava = DemoUserSeeder.DemoUsers[0].Email;
    private static readonly string _ben = DemoUserSeeder.DemoUsers[1].Email;

    public static IReadOnlyList<DemoBooking> DemoBookings { get; } =
    [
        new(_ava, "Main Hall", 7, new(10, 0), new(14, 0), "Harper–Lee wedding", "Olivia Harper", "olivia.harper@example.com", 150, BookingStatus.Confirmed),
        new(_ben, "Main Hall", 7, new(14, 0), new(18, 0), "Northwind product launch", "Northwind Traders", "events@northwind.example", 120, BookingStatus.Tentative),
        new(_ava, "Main Hall", 14, new(9, 0), new(17, 0), "Regional medical conference", "Contoso Health", "events@contoso.example", 180, BookingStatus.Tentative),
        new(_ava, "Boardroom", 2, new(9, 0), new(11, 0), "Quarterly board meeting", "Fabrikam Inc", null, 12, BookingStatus.Lead),
        new(_ben, "Boardroom", 2, new(9, 30), new(11, 30), "Strategy workshop", "Tailspin Toys", "office@tailspin.example", 15, BookingStatus.Lead),
        new(_ava, "Boardroom", 1, new(14, 0), new(15, 30), "Investor briefing", "Woodgrove Bank", null, 8, BookingStatus.Confirmed),
        new(_ben, "Garden Terrace", 3, new(18, 0), new(21, 0), "Alumni reunion", "Lakeside University", "alumni@lakeside.example", 70, BookingStatus.Confirmed),
        new(_ben, "Garden Terrace", 10, new(12, 0), new(16, 0), "Spring brunch", "Liam Brooks", "liam.brooks@example.com", 40, BookingStatus.Cancelled),
        new(_ava, "Garden Terrace", -3, new(18, 0), new(22, 0), "Martinez 40th birthday", "Sofia Martinez", "sofia.martinez@example.com", 60, BookingStatus.Completed),
        new(_ben, "Garden Terrace", -7, new(19, 0), new(22, 0), "Graduation dinner", "Noah Bennett", null, 50, BookingStatus.Completed),
    ];

    public async Task<int> SeedAsync(CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var added = await AddDemoBookingsAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
            return added;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<int> AddDemoBookingsAsync(CancellationToken cancellationToken)
    {
        if (await bookings.AnyAsync(cancellationToken))
        {
            return 0;
        }

        var coordinatorIds = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var email in DemoBookings.Select(demo => demo.CoordinatorEmail).Distinct())
        {
            var coordinator = await users.FindByEmailAsync(EmailAddress.Parse(email), cancellationToken)
                ?? throw new InvalidOperationException($"Demo coordinator {email} must be seeded before the demo bookings.");
            coordinatorIds.Add(email, coordinator.Id);
        }

        var roomsByName = (await rooms.ListAsync(cancellationToken)).ToDictionary(room => room.Name, StringComparer.Ordinal);
        var today = clock.Today();
        var now = clock.Now();
        var beforeEveryDemoBooking = today.AddDays(DemoBookings.Min(demo => demo.DaysFromToday) - 1).ToDateTime(TimeOnly.MinValue);
        var seeded = new List<Booking>();

        foreach (var demo in DemoBookings)
        {
            var room = roomsByName[demo.RoomName];
            var date = today.AddDays(demo.DaysFromToday);
            var form = BookingForm.ForNewBooking(
                demo.EventName, demo.ClientName, demo.ClientEmail, room.Id, room, date, demo.Start, demo.End, demo.Guests, null, beforeEveryDemoBooking);
            if (!form.IsValid)
            {
                throw new InvalidOperationException($"Demo booking \"{demo.EventName}\" breaks the booking rules.");
            }

            var booking = Booking.Create(coordinatorIds[demo.CoordinatorEmail], form.Value, timeProvider.GetUtcNow());
            var sameRoomAndDay = seeded.Where(other => other.Room.Id == room.Id && other.Slot.Date == date).ToList();
            if (demo.Status != BookingStatus.Lead
                && new RoomDaySchedule(room, date, sameRoomAndDay).ChangeStatus(booking, demo.Status, now) is { } conflict)
            {
                throw new InvalidOperationException($"Demo booking \"{demo.EventName}\" cannot be {demo.Status}: {conflict.Message}");
            }

            seeded.Add(booking);
            bookings.Add(booking);
        }

        return seeded.Count;
    }
}
