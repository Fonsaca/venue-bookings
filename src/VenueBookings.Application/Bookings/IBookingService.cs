using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Application.Bookings;

public interface IBookingService
{
    Task<Validated<BookingListing>> ListAsync(ListBookingsRequest request, Guid viewerId, CancellationToken cancellationToken);

    Task<Booking?> FindAsync(Guid bookingId, Guid viewerId, CancellationToken cancellationToken);

    Task<BookingResult> CreateAsync(SaveBookingRequest request, Guid coordinatorId, CancellationToken cancellationToken);

    Task<BookingResult> UpdateAsync(Guid bookingId, SaveBookingRequest request, Guid viewerId, CancellationToken cancellationToken);

    Task<BookingResult> ChangeStatusAsync(
        Guid bookingId,
        ChangeBookingStatusRequest request,
        Guid viewerId,
        CancellationToken cancellationToken);

    Task<BookingResult> DeleteAsync(Guid bookingId, Guid viewerId, CancellationToken cancellationToken);
}
