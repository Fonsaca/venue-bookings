using VenueBookings.Domain.Bookings;

namespace VenueBookings.DbSetup;

public sealed record DemoBooking(
    string CoordinatorEmail,
    string RoomName,
    int DaysFromToday,
    TimeOnly Start,
    TimeOnly End,
    string EventName,
    string ClientName,
    string? ClientEmail,
    int Guests,
    BookingStatus Status);
