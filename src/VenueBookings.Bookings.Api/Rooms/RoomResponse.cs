using VenueBookings.Domain.Rooms;

namespace VenueBookings.Bookings.Api.Rooms;

public sealed record RoomResponse(Guid Id, string Name, int Capacity)
{
    public static RoomResponse From(Room room) => new(room.Id, room.Name, room.Capacity);
}
