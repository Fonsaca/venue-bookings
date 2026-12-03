using Microsoft.EntityFrameworkCore;
using VenueBookings.Application.Bookings;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;

namespace VenueBookings.Infrastructure.Database.Bookings;

public sealed class BookingRepository(VenueBookingsDbContext context) : IBookingRepository, IRoomDayScheduleRepository
{
    public async Task<Booking?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await WithRoom().SingleOrDefaultAsync(booking => booking.Id == id, cancellationToken);
        return entity is null ? null : BookingEntityConverter.ToDomain(entity);
    }

    public async Task<IReadOnlyList<Booking>> ListAsync(BookingListCriteria criteria, CancellationToken cancellationToken)
    {
        var query = WithRoom().Where(booking => booking.Date >= criteria.From);
        if (criteria.To is { } to)
        {
            query = query.Where(booking => booking.Date <= to);
        }

        if (criteria.RoomId is { } roomId)
        {
            query = query.Where(booking => booking.RoomId == roomId);
        }

        var viewerId = criteria.ViewerId;
        var ownStatuses = criteria.OwnStatuses.Select(BookingEntityConverter.ToColumn).ToList();
        var othersStatuses = criteria.OthersStatuses.Select(BookingEntityConverter.ToColumn).ToList();
        query = query.Where(booking =>
            (booking.CoordinatorId == viewerId && ownStatuses.Contains(booking.Status))
            || (booking.CoordinatorId != viewerId && othersStatuses.Contains(booking.Status)));

        var entities = await query.ToListAsync(cancellationToken);
        return [.. entities.Select(BookingEntityConverter.ToDomain)];
    }

    public Task<bool> AnyAsync(CancellationToken cancellationToken) => context.Bookings.AnyAsync(cancellationToken);

    public void Add(Booking booking) => context.Bookings.Add(BookingEntityConverter.ToEntity(booking));

    public void Update(Booking booking) => context.Bookings.Update(BookingEntityConverter.ToEntity(booking));

    public void Remove(Booking booking) => context.Bookings.Remove(BookingEntityConverter.ToEntity(booking));

    public async Task<RoomDaySchedule> LoadForUpdateAsync(Room room, DateOnly day, CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlAsync($"SELECT 1 FROM rooms WHERE id = {room.Id} FOR UPDATE", cancellationToken);

        var entities = await WithRoom()
            .Where(booking => booking.RoomId == room.Id && booking.Date == day)
            .ToListAsync(cancellationToken);

        return new RoomDaySchedule(room, day, [.. entities.Select(BookingEntityConverter.ToDomain)]);
    }

    private IQueryable<BookingEntity> WithRoom() => context.Bookings.AsNoTracking().Include(booking => booking.Room);
}
