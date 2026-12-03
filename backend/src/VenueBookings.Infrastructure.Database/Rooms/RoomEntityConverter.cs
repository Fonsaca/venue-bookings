using VenueBookings.Domain.Rooms;

namespace VenueBookings.Infrastructure.Database.Rooms;

public static class RoomEntityConverter
{
    public static RoomEntity ToEntity(Room room) => new()
    {
        Id = room.Id,
        Name = room.Name,
        Capacity = room.Capacity,
    };

    public static Room ToDomain(RoomEntity entity) => new(entity.Id, entity.Name, entity.Capacity);
}
