using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;
using VenueBookings.Domain.Validation;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.TestSupport.Bookings;

public sealed class BookingFormBuilder
{
    private string? _eventName = "Harper wedding";
    private string? _clientName = "Olivia Harper";
    private string? _clientEmail = "olivia.harper@example.com";
    private Guid? _roomId = TestRooms.MainHall.Id;
    private Room? _room = TestRooms.MainHall;
    private DateOnly? _date = BookingBuilder.Day;
    private TimeOnly? _start = new(10, 0);
    private TimeOnly? _end = new(14, 0);
    private int? _guests = 20;
    private string? _notes;
    private DateTime _now = BookingBuilder.Now;

    public BookingFormBuilder WithEventName(string? eventName)
    {
        _eventName = eventName;
        return this;
    }

    public BookingFormBuilder WithClientName(string? clientName)
    {
        _clientName = clientName;
        return this;
    }

    public BookingFormBuilder WithClientEmail(string? clientEmail)
    {
        _clientEmail = clientEmail;
        return this;
    }

    public BookingFormBuilder InRoom(Room room)
    {
        _roomId = room.Id;
        _room = room;
        return this;
    }

    public BookingFormBuilder InRoom(Guid? roomId, Room? room)
    {
        _roomId = roomId;
        _room = room;
        return this;
    }

    public BookingFormBuilder On(DateOnly? date)
    {
        _date = date;
        return this;
    }

    public BookingFormBuilder From(int startHour, int endHour) => From(new TimeOnly(startHour, 0), new TimeOnly(endHour, 0));

    public BookingFormBuilder From(TimeOnly? start, TimeOnly? end)
    {
        _start = start;
        _end = end;
        return this;
    }

    public BookingFormBuilder WithGuests(int? guests)
    {
        _guests = guests;
        return this;
    }

    public BookingFormBuilder WithNotes(string? notes)
    {
        _notes = notes;
        return this;
    }

    public BookingFormBuilder At(DateTime now)
    {
        _now = now;
        return this;
    }

    public Validated<BookingForm> ForNewBooking() =>
        BookingForm.ForNewBooking(_eventName, _clientName, _clientEmail, _roomId, _room, _date, _start, _end, _guests, _notes, _now);

    public Validated<BookingForm> ForChangeOf(Booking booking) =>
        BookingForm.ForChangeOf(booking, _eventName, _clientName, _clientEmail, _roomId, _room, _date, _start, _end, _guests, _notes, _now);

    public BookingForm BuildForChangeOf(Booking booking) =>
        ForChangeOf(booking).Value ?? throw new InvalidOperationException("The builder produced an invalid booking form.");
}
