using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.TestSupport.Bookings;

public sealed class BookingBuilder
{
    public static DateTime Now { get; } = new(2026, 3, 1, 9, 0, 0);
    public static DateOnly Day { get; } = new(2026, 3, 14);

    private Guid _coordinatorId = TestCoordinators.Ava;
    private string _eventName = "Harper wedding";
    private Room _room = TestRooms.MainHall;
    private DateOnly _date = Day;
    private TimeOnly _start = new(10, 0);
    private TimeOnly _end = new(14, 0);
    private int _guests = 20;
    private BookingStatus _status = BookingStatus.Lead;
    private DateTimeOffset _createdAt = new(2026, 3, 1, 14, 0, 0, TimeSpan.Zero);

    public BookingBuilder OwnedBy(Guid coordinatorId)
    {
        _coordinatorId = coordinatorId;
        return this;
    }

    public BookingBuilder Named(string eventName)
    {
        _eventName = eventName;
        return this;
    }

    public BookingBuilder InRoom(Room room)
    {
        _room = room;
        return this;
    }

    public BookingBuilder On(DateOnly date)
    {
        _date = date;
        return this;
    }

    public BookingBuilder From(int startHour, int endHour) => From(new TimeOnly(startHour, 0), new TimeOnly(endHour, 0));

    public BookingBuilder From(TimeOnly start, TimeOnly end)
    {
        _start = start;
        _end = end;
        return this;
    }

    public BookingBuilder WithGuests(int guests)
    {
        _guests = guests;
        return this;
    }

    public BookingBuilder WithStatus(BookingStatus status)
    {
        _status = status;
        return this;
    }

    public BookingBuilder CreatedAt(DateTimeOffset createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public Booking Build()
    {
        var form = BookingForm.ForNewBooking(
            _eventName, "Olivia Harper", "olivia.harper@example.com", _room.Id, _room, _date, _start, _end, _guests, null, Now);
        if (!form.IsValid)
        {
            throw new InvalidOperationException("The builder produced an invalid booking form.");
        }

        var booking = Booking.Create(_coordinatorId, form.Value, _createdAt);
        if (_status != BookingStatus.Lead
            && new RoomDaySchedule(_room, _date, []).ChangeStatus(booking, _status, booking.Slot.EndsAt) is { } conflict)
        {
            throw new InvalidOperationException($"The builder could not reach {_status}: {conflict.Message}");
        }

        return booking;
    }
}
