using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;

namespace VenueBookings.Application.Bookings;

public interface IRoomDayScheduleRepository
{
    /// <summary>Locks the room until the current transaction ends, then loads its bookings of that day.</summary>
    Task<RoomDaySchedule> LoadForUpdateAsync(Room room, DateOnly day, CancellationToken cancellationToken);
}
