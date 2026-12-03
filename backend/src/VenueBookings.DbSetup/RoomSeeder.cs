using VenueBookings.Application;
using VenueBookings.Application.Rooms;
using VenueBookings.Domain.Rooms;

namespace VenueBookings.DbSetup;

public sealed class RoomSeeder(IRoomRepository rooms, IUnitOfWork unitOfWork)
{
    public static IReadOnlyList<VenueRoom> VenueRooms { get; } =
    [
        new("Main Hall", 200),
        new("Garden Terrace", 80),
        new("Boardroom", 20),
    ];

    public async Task<int> SeedAsync(CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var existing = (await rooms.ListAsync(cancellationToken)).Select(room => room.Name).ToHashSet(StringComparer.Ordinal);
            var missing = VenueRooms.Where(venueRoom => !existing.Contains(venueRoom.Name)).ToList();

            foreach (var venueRoom in missing)
            {
                rooms.Add(new Room(Guid.CreateVersion7(), venueRoom.Name, venueRoom.Capacity));
            }

            await unitOfWork.CommitAsync(cancellationToken);
            return missing.Count;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
