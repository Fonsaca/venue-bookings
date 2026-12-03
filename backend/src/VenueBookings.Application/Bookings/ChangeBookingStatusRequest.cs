using VenueBookings.Domain.Bookings;

namespace VenueBookings.Application.Bookings;

public sealed record ChangeBookingStatusRequest
{
    public required BookingStatus Status { get; init; }
}
