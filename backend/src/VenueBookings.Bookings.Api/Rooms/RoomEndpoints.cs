using Microsoft.AspNetCore.Http.HttpResults;
using VenueBookings.Application.Rooms;

namespace VenueBookings.Bookings.Api.Rooms;

public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/rooms", ListAsync)
            .WithName("ListRooms")
            .WithTags("Rooms")
            .WithSummary("Lists the venue's rooms and how many guests each holds.")
            .AllowAnonymous();

        return endpoints;
    }

    private static async Task<Ok<RoomResponse[]>> ListAsync(IRoomService rooms, CancellationToken cancellationToken) =>
        TypedResults.Ok((await rooms.ListAsync(cancellationToken)).Select(RoomResponse.From).ToArray());
}
