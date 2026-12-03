namespace VenueBookings.Application.Bookings;

public sealed record SaveBookingRequest(
    string? EventName,
    string? ClientName,
    string? ClientEmail,
    Guid? RoomId,
    DateOnly? Date,
    TimeOnly? Start,
    TimeOnly? End,
    int? Guests,
    string? Notes);
