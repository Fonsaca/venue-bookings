using Microsoft.EntityFrameworkCore;
using VenueBookings.Application.Rooms;
using VenueBookings.Domain.Rooms;

namespace VenueBookings.Infrastructure.Database.Rooms;

public sealed class RoomRepository(VenueBookingsDbContext context) : IRoomRepository
{
    public async Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await context.Rooms.AsNoTracking().OrderBy(room => room.Name).ToListAsync(cancellationToken);
        return [.. entities.Select(RoomEntityConverter.ToDomain)];
    }

    public async Task<Room?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await context.Rooms.AsNoTracking().SingleOrDefaultAsync(room => room.Id == id, cancellationToken);
        return entity is null ? null : RoomEntityConverter.ToDomain(entity);
    }

    public void Add(Room room) => context.Rooms.Add(RoomEntityConverter.ToEntity(room));
}
