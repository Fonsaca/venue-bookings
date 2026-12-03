using VenueBookings.Domain.Rooms;

namespace VenueBookings.TestSupport.Rooms;

public static class TestRooms
{
    public static Room MainHall { get; } = new(Guid.Parse("0193a000-0000-7000-8000-000000000001"), "Main Hall", 200);
    public static Room GardenTerrace { get; } = new(Guid.Parse("0193a000-0000-7000-8000-000000000002"), "Garden Terrace", 80);
    public static Room Boardroom { get; } = new(Guid.Parse("0193a000-0000-7000-8000-000000000003"), "Boardroom", 20);

    public static IReadOnlyList<Room> All { get; } = [MainHall, GardenTerrace, Boardroom];
}
