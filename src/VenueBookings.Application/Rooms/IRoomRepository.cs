using VenueBookings.Domain.Rooms;

namespace VenueBookings.Application.Rooms;

public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken);

    Task<Room?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    void Add(Room room);
}
