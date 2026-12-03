using VenueBookings.Application.Rooms;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Application.Tests.Rooms;

public sealed class RoomServiceTests
{
    [Fact]
    public async Task Lists_every_room_of_the_venue()
    {
        var rooms = await new RoomService(new FakeRoomRepository()).ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(TestRooms.All, rooms);
    }
}
