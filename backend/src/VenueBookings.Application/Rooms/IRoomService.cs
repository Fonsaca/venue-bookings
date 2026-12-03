using VenueBookings.Domain.Rooms;

namespace VenueBookings.Application.Rooms;

public interface IRoomService
{
    Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken);
}
