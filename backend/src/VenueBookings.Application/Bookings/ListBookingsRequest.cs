using VenueBookings.Domain.Bookings;

namespace VenueBookings.Application.Bookings;

public sealed record ListBookingsRequest(BookingStatus[]? Status, Guid? RoomId, DateOnly? From, DateOnly? To);
