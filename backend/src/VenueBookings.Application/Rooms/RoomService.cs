using VenueBookings.Domain.Rooms;

namespace VenueBookings.Application.Rooms;

public sealed class RoomService(IRoomRepository rooms) : IRoomService
{
    public Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken) => rooms.ListAsync(cancellationToken);
}
