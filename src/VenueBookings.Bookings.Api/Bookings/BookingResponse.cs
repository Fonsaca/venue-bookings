using VenueBookings.Domain.Bookings;

namespace VenueBookings.Bookings.Api.Bookings;

public sealed record BookingResponse(
    Guid Id,
    string EventName,
    string ClientName,
    string? ClientEmail,
    Guid RoomId,
    string RoomName,
    DateOnly Date,
    TimeOnly Start,
    TimeOnly End,
    int Guests,
    string? Notes,
    BookingStatus Status,
    IReadOnlyList<BookingStatus> NextStatuses,
    bool CanBeDeleted,
    DateTimeOffset CreatedAt)
{
    public static BookingResponse From(Booking booking, DateTime now) => new(
        booking.Id,
        booking.EventName,
        booking.ClientName,
        booking.ClientEmail?.Value,
        booking.Room.Id,
        booking.Room.Name,
        booking.Slot.Date,
        booking.Slot.Start,
        booking.Slot.End,
        booking.Guests,
        booking.Notes,
        booking.Status,
        booking.NextStatusesAt(now),
        booking.CanBeDeleted,
        booking.CreatedAt);
}
