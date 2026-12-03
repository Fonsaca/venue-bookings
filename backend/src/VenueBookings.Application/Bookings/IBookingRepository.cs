using VenueBookings.Domain.Bookings;

namespace VenueBookings.Application.Bookings;

public interface IBookingRepository
{
    Task<Booking?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> ListAsync(BookingListCriteria criteria, CancellationToken cancellationToken);

    Task<bool> AnyAsync(CancellationToken cancellationToken);

    void Add(Booking booking);

    void Update(Booking booking);

    void Remove(Booking booking);
}
