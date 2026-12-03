namespace VenueBookings.Infrastructure.Database.Rooms;

public sealed class RoomEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Capacity { get; set; }
}
