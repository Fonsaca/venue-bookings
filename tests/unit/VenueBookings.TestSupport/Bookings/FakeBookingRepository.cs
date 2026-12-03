using VenueBookings.Application.Bookings;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;

namespace VenueBookings.TestSupport.Bookings;

public sealed class FakeBookingRepository : IBookingRepository, IRoomDayScheduleRepository
{
    private readonly List<Booking> _bookings = [];

    private readonly List<Booking> _updated = [];

    public IReadOnlyList<Booking> Bookings => _bookings;

    public IReadOnlyList<Booking> Updated => _updated;

    public FakeBookingRepository With(params Booking[] bookings)
    {
        _bookings.AddRange(bookings);
        return this;
    }

    public void Clear() => _bookings.Clear();

    public Task<Booking?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_bookings.Find(booking => booking.Id == id));

    public Task<IReadOnlyList<Booking>> ListAsync(BookingListCriteria criteria, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Booking>>([.. _bookings.Where(criteria.Matches)]);

    public Task<bool> AnyAsync(CancellationToken cancellationToken) => Task.FromResult(_bookings.Count > 0);

    public void Add(Booking booking) => _bookings.Add(booking);

    public void Update(Booking booking) => _updated.Add(booking);

    public void Remove(Booking booking) => _bookings.Remove(booking);

    public Task<RoomDaySchedule> LoadForUpdateAsync(Room room, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult(new RoomDaySchedule(
            room,
            day,
            [.. _bookings.Where(booking => booking.Room.Id == room.Id && booking.Slot.Date == day)]));
}
