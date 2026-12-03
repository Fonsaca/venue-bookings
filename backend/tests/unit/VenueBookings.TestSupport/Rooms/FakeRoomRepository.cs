using VenueBookings.Application.Rooms;
using VenueBookings.Domain.Rooms;

namespace VenueBookings.TestSupport.Rooms;

public sealed class FakeRoomRepository : IRoomRepository
{
    private readonly List<Room> _rooms = [.. TestRooms.All];

    public Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Room>>([.. _rooms]);

    public Task<Room?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_rooms.Find(room => room.Id == id));

    public void Add(Room room) => _rooms.Add(room);
}
